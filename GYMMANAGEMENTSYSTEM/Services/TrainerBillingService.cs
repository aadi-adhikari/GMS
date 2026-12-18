using Microsoft.EntityFrameworkCore;
using GYMMANAGEMENTSYSTEM.Data;
using GYMMANAGEMENTSYSTEM.Models;
using GYMMANAGEMENTSYSTEM.Services;
using System.Net;
using System.Text;
// ...existing usings

public class TrainerBillingService
{
    private readonly AppDbContext dbContext;
    private readonly IEmailService emailService;
    private readonly ILogger<TrainerBillingService> logger;

    public TrainerBillingService(
        AppDbContext dbContext,
        IEmailService emailService,
        ILogger<TrainerBillingService> logger)
    {
        this.dbContext = dbContext;
        this.emailService = emailService;
        this.logger = logger;
    }

    // GenerateInvoiceAsync stays unchanged

    public async Task<TrainerInvoiceSendResult> SendInvoiceAsync(int invoiceId, int? trainerProfileId = null)
    {
        var invoice = await dbContext.TrainerInvoices
            .Include(i => i.Items)
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == invoiceId);

        // Treat "not yours" the same as "not found" so trainers can't probe other trainers' invoices
        if (invoice == null || (trainerProfileId.HasValue && invoice.TrainerProfileId != trainerProfileId.Value))
        {
            return new TrainerInvoiceSendResult(false, "Invoice not found.");
        }

        if (invoice.Status is TrainerInvoiceStatus.Paid or TrainerInvoiceStatus.Superseded)
        {
            return new TrainerInvoiceSendResult(false, "This invoice is already settled or has been replaced by a newer invoice.");
        }

        // ADJUST: use whatever your Member/User entity exposes for name and email
        var member = await dbContext.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == invoice.MemberId);
        if (member == null || string.IsNullOrWhiteSpace(member.Email))
        {
            return new TrainerInvoiceSendResult(false, "The member does not have an email address on file.");
        }

        // ADJUST: replace with your real trainer display name source
        var trainerName = await dbContext.TrainerProfiles.AsNoTracking()
            .Where(t => t.Id == invoice.TrainerProfileId)
            .Select(t => t.User.UserName)   // e.g. t.User.FullName
            .FirstOrDefaultAsync() ?? "Your trainer";

        var memberName = member.UserName ?? member.Email;   // e.g. member.FullName
        var amountPaid = invoice.Payments.Sum(p => p.Amount);
        var outstanding = Math.Max(0, invoice.TotalAmount - amountPaid);

        var subject = $"Invoice {invoice.InvoiceNumber} from {trainerName}";
        var body = BuildInvoiceEmailBody(invoice, memberName, trainerName, amountPaid, outstanding);

        try
        {
            await emailService.SendEmailAsync(member.Email, subject, body);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to email trainer invoice {InvoiceId} to member {MemberId}", invoice.Id, invoice.MemberId);
            // Status is untouched, so the invoice stays Unbilled and can be retried
            return new TrainerInvoiceSendResult(false, "The email could not be sent. Please try again.");
        }

        invoice.SentAtUtc = DateTime.UtcNow;
        if (invoice.Status == TrainerInvoiceStatus.Unbilled)
        {
            invoice.Status = TrainerInvoiceStatus.Billed;
        }
        // Billed / PartiallyPaid invoices keep their status: re-sending acts as a reminder

        await dbContext.SaveChangesAsync();
        return new TrainerInvoiceSendResult(true, null);
    }

    private static string BuildInvoiceEmailBody(
        TrainerInvoice invoice, string memberName, string trainerName, decimal amountPaid, decimal outstanding)
    {
        static string E(string? s) => WebUtility.HtmlEncode(s ?? string.Empty);

        var sb = new StringBuilder();
        sb.Append("<div style=\"font-family:Arial,sans-serif;max-width:600px;margin:auto;color:#222\">");
        sb.Append($"<h2>Invoice {E(invoice.InvoiceNumber)}</h2>");
        sb.Append($"<p>Hi {E(memberName)},</p>");
        sb.Append($"<p>Here is your training invoice from <strong>{E(trainerName)}</strong> ");
        sb.Append($"for {invoice.PeriodStartUtc:dd MMM yyyy} &ndash; {invoice.PeriodEndUtc:dd MMM yyyy} (UTC).</p>");

        sb.Append("<table style=\"width:100%;border-collapse:collapse\">");
        sb.Append("<tr style=\"background:#f3f3f3\"><th align=\"left\" style=\"padding:8px\">Session date (UTC)</th>");
        sb.Append("<th align=\"right\" style=\"padding:8px\">Rate</th><th align=\"right\" style=\"padding:8px\">Amount</th></tr>");
        foreach (var item in invoice.Items.OrderBy(i => i.SessionDateUtc))
        {
            sb.Append("<tr>");
            sb.Append($"<td style=\"padding:8px;border-bottom:1px solid #eee\">{item.SessionDateUtc:dd MMM yyyy HH:mm}</td>");
            sb.Append($"<td align=\"right\" style=\"padding:8px;border-bottom:1px solid #eee\">{item.RatePerSession:N2}</td>");
            sb.Append($"<td align=\"right\" style=\"padding:8px;border-bottom:1px solid #eee\">{item.Amount:N2}</td>");
            sb.Append("</tr>");
        }
        sb.Append("</table>");

        sb.Append("<table style=\"width:100%;margin-top:16px\">");
        if (invoice.PreviousOutstandingBalance > 0)
            sb.Append($"<tr><td>Previous outstanding balance</td><td align=\"right\">{invoice.PreviousOutstandingBalance:N2}</td></tr>");
        sb.Append($"<tr><td>Session subtotal</td><td align=\"right\">{invoice.SessionSubtotal:N2}</td></tr>");
        sb.Append($"<tr><td><strong>Total</strong></td><td align=\"right\"><strong>{invoice.TotalAmount:N2}</strong></td></tr>");
        if (amountPaid > 0)
            sb.Append($"<tr><td>Paid so far</td><td align=\"right\">{amountPaid:N2}</td></tr>");
        sb.Append($"<tr><td><strong>Amount due</strong></td><td align=\"right\"><strong>{outstanding:N2}</strong></td></tr>");
        sb.Append("</table>");

        sb.Append("<p style=\"margin-top:24px\">Please contact your trainer or the front desk to arrange payment.</p>");
        sb.Append("</div>");
        return sb.ToString();
    }
}

public sealed record TrainerInvoiceSendResult(bool Success, string? ErrorMessage);