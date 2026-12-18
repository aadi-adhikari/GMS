using GYMMANAGEMENTSYSTEM.Data;
using GYMMANAGEMENTSYSTEM.Models;
using GYMMANAGEMENTSYSTEM.Services;
using GYMMANAGEMENTSYSTEM.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GYMMANAGEMENTSYSTEM.Controllers
{
    [Authorize]
    public class TrainerBillingController : Controller
    {
        private readonly AppDbContext dbContext;
        private readonly UserManager<Users> userManager;
        private readonly TrainerBillingService billingService;
        private readonly INotificationService notificationService;

        public TrainerBillingController(
            AppDbContext dbContext,
            UserManager<Users> userManager,
            TrainerBillingService billingService,
            INotificationService notificationService)
        {
            this.dbContext = dbContext;
            this.userManager = userManager;
            this.billingService = billingService;
            this.notificationService = notificationService;
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = new TrainerBillingOverviewViewModel
            {
                Accounts = await dbContext.TrainerBookings
                    .AsNoTracking()
                    .Where(booking => booking.Status == TrainerBookingStatus.Completed)
                    .GroupBy(booking => new
                    {
                        booking.MemberId,
                        MemberName = booking.Member.FullName,
                        MemberEmail = booking.Member.Email,
                        booking.TrainerProfileId,
                        TrainerName = booking.TrainerProfile.User.FullName,
                        booking.TrainerProfile.SessionFee
                    })
                    .Select(group => new TrainerBillingAccountViewModel
                    {
                        MemberId = group.Key.MemberId,
                        MemberName = group.Key.MemberName,
                        MemberEmail = group.Key.MemberEmail ?? string.Empty,
                        TrainerProfileId = group.Key.TrainerProfileId,
                        TrainerName = group.Key.TrainerName,
                        SessionFee = group.Key.SessionFee,
                        UnbilledSessionCount = group.Count(booking => !dbContext.TrainerInvoiceItems.Any(item => item.TrainerBookingId == booking.Id)),
                        UnbilledAmount = group.Count(booking => !dbContext.TrainerInvoiceItems.Any(item => item.TrainerBookingId == booking.Id)) * group.Key.SessionFee
                    })
                    .ToListAsync(),
                Invoices = await dbContext.TrainerInvoices
                    .AsNoTracking()
                    .Include(invoice => invoice.Member)
                    .Include(invoice => invoice.TrainerProfile).ThenInclude(profile => profile.User)
                    .Include(invoice => invoice.Payments)
                    .OrderByDescending(invoice => invoice.CreatedAtUtc)
                    .Select(invoice => new TrainerInvoiceListItemViewModel
                    {
                        Id = invoice.Id,
                        InvoiceNumber = invoice.InvoiceNumber,
                        MemberName = invoice.Member.FullName,
                        MemberEmail = invoice.Member.Email ?? string.Empty,
                        TrainerName = invoice.TrainerProfile.User.FullName,
                        PeriodStartUtc = invoice.PeriodStartUtc,
                        PeriodEndUtc = invoice.PeriodEndUtc,
                        PreviousOutstandingBalance = invoice.PreviousOutstandingBalance,
                        SessionSubtotal = invoice.SessionSubtotal,
                        TotalAmount = invoice.TotalAmount,
                        AmountPaid = invoice.Payments.Sum(payment => payment.Amount),
                        OutstandingBalance = Math.Max(0, invoice.TotalAmount - invoice.Payments.Sum(payment => payment.Amount)),
                        Status = invoice.Status,
                        CreatedAtUtc = invoice.CreatedAtUtc,
                        SentAtUtc = invoice.SentAtUtc
                    })
                    .ToListAsync()
            };

            var openBalances = await dbContext.TrainerInvoices.AsNoTracking()
                .Where(invoice => invoice.Status == TrainerInvoiceStatus.Billed || invoice.Status == TrainerInvoiceStatus.PartiallyPaid)
                .Select(invoice => new { invoice.MemberId, invoice.TrainerProfileId, invoice.TotalAmount, Paid = invoice.Payments.Sum(payment => (decimal?)payment.Amount) ?? 0 })
                .ToListAsync();
            foreach (var account in model.Accounts)
            {
                account.OutstandingBalance = openBalances
                    .Where(invoice => invoice.MemberId == account.MemberId && invoice.TrainerProfileId == account.TrainerProfileId)
                    .Sum(invoice => Math.Max(0, invoice.TotalAmount - invoice.Paid));
            }
            return View(model);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Generate(GenerateTrainerInvoiceViewModel model)
        {
            if (!ModelState.IsValid || !model.PeriodStartLocal.HasValue || !model.PeriodEndLocal.HasValue)
            {
                TempData["ErrorMessage"] = "Enter a valid billing period.";
                return RedirectToAction(nameof(Index));
            }

            var startLocal = DateTime.SpecifyKind(model.PeriodStartLocal.Value.Date, DateTimeKind.Local);
            var endLocal = DateTime.SpecifyKind(model.PeriodEndLocal.Value.Date.AddDays(1), DateTimeKind.Local);
            var result = await billingService.GenerateInvoiceAsync(model.MemberId, model.TrainerProfileId, startLocal.ToUniversalTime(), endLocal.ToUniversalTime());
            if (result.Invoice == null)
            {
                TempData["ErrorMessage"] = result.ErrorMessage;
                return RedirectToAction(nameof(Index));
            }

            TempData["SuccessMessage"] = $"Invoice {result.Invoice.InvoiceNumber} was generated as a draft. Send it to the member to bill the sessions.";
            return RedirectToAction(nameof(Details), new { id = result.Invoice.Id });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(int id)
        {
            var invoice = await dbContext.TrainerInvoices
                .Include(item => item.Member)
                .Include(item => item.TrainerProfile).ThenInclude(profile => profile.User)
                .Include(item => item.Items)
                .FirstOrDefaultAsync(item => item.Id == id && item.Status == TrainerInvoiceStatus.Unbilled);
            if (invoice == null) return NotFound();

            var itemLines = string.Join("<br>", invoice.Items.OrderBy(item => item.SessionDateUtc)
                .Select(item => $"{item.SessionDateUtc.ToLocalTime():d}: {item.RatePerSession:C}"));
            var body = $"<h2>Training invoice {invoice.InvoiceNumber}</h2><p>Member: {invoice.Member.FullName}</p>"
                + $"<p>Trainer: {invoice.TrainerProfile.User.FullName}</p><p>Billing period: {invoice.PeriodStartUtc.ToLocalTime():d} - {invoice.PeriodEndUtc.AddTicks(-1).ToLocalTime():d}</p>"
                + $"<p>Completed sessions:<br>{itemLines}</p><p>Previous outstanding balance: {invoice.PreviousOutstandingBalance:C}</p>"
                + $"<p>Sessions: {invoice.Items.Count} × {(invoice.Items.FirstOrDefault()?.RatePerSession ?? 0):C} = {invoice.SessionSubtotal:C}</p><h3>Total payable: {invoice.TotalAmount:C}</h3>";
            if (!await notificationService.SendEmailAsync(invoice.Member.Email, $"Training invoice {invoice.InvoiceNumber}", body))
            {
                TempData["ErrorMessage"] = "The bill could not be emailed. It remains an unbilled draft so you can retry.";
                return RedirectToAction(nameof(Details), new { id });
            }

            invoice.Status = TrainerInvoiceStatus.Billed;
            invoice.SentAtUtc = DateTime.UtcNow;
            await dbContext.SaveChangesAsync();
            TempData["SuccessMessage"] = "The bill was sent to the member.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordPayment(RecordTrainerInvoicePaymentViewModel model)
        {
            if (!ModelState.IsValid) return RedirectToAction(nameof(Details), new { id = model.InvoiceId });
            var invoice = await dbContext.TrainerInvoices
                .Include(item => item.Payments)
                .FirstOrDefaultAsync(item => item.Id == model.InvoiceId && item.Status != TrainerInvoiceStatus.Superseded && item.Status != TrainerInvoiceStatus.Unbilled);
            if (invoice == null) return NotFound();
            var paid = invoice.Payments.Sum(payment => payment.Amount);
            if (model.Amount > invoice.TotalAmount - paid)
            {
                TempData["ErrorMessage"] = "Payment cannot exceed the invoice's outstanding balance.";
                return RedirectToAction(nameof(Details), new { id = invoice.Id });
            }
            var admin = await userManager.GetUserAsync(User);
            invoice.Payments.Add(new TrainerInvoicePayment
            {
                Amount = model.Amount,
                Reference = model.Reference?.Trim(),
                Notes = model.Notes?.Trim(),
                RecordedByAdminId = admin?.Id,
                PaidAtUtc = DateTime.UtcNow
            });
            invoice.Status = paid + model.Amount >= invoice.TotalAmount ? TrainerInvoiceStatus.Paid : TrainerInvoiceStatus.PartiallyPaid;
            await dbContext.SaveChangesAsync();
            TempData["SuccessMessage"] = "Payment recorded.";
            return RedirectToAction(nameof(Details), new { id = invoice.Id });
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var invoice = await GetInvoiceDetails(id);
            return invoice == null ? NotFound() : View(invoice);
        }

        [Authorize(Roles = "User")]
        [HttpGet]
        public async Task<IActionResult> MyInvoices()
        {
            var member = await userManager.GetUserAsync(User);
            if (member == null) return Challenge();
            var invoices = await dbContext.TrainerInvoices.AsNoTracking()
                .Where(invoice => invoice.MemberId == member.Id)
                .OrderByDescending(invoice => invoice.CreatedAtUtc)
                .Select(invoice => new TrainerInvoiceListItemViewModel
                {
                    Id = invoice.Id,
                    InvoiceNumber = invoice.InvoiceNumber,
                    MemberName = invoice.Member.FullName,
                    MemberEmail = invoice.Member.Email ?? string.Empty,
                    TrainerName = invoice.TrainerProfile.User.FullName,
                    PeriodStartUtc = invoice.PeriodStartUtc,
                    PeriodEndUtc = invoice.PeriodEndUtc,
                    PreviousOutstandingBalance = invoice.PreviousOutstandingBalance,
                    SessionSubtotal = invoice.SessionSubtotal,
                    TotalAmount = invoice.TotalAmount,
                    AmountPaid = invoice.Payments.Sum(payment => payment.Amount),
                    OutstandingBalance = Math.Max(0, invoice.TotalAmount - invoice.Payments.Sum(payment => payment.Amount)),
                    Status = invoice.Status,
                    CreatedAtUtc = invoice.CreatedAtUtc,
                    SentAtUtc = invoice.SentAtUtc
                }).ToListAsync();
            var openBalances = invoices.Where(invoice => invoice.Status == TrainerInvoiceStatus.Billed || invoice.Status == TrainerInvoiceStatus.PartiallyPaid).Sum(invoice => invoice.OutstandingBalance);
            var unbilled = await dbContext.TrainerBookings.AsNoTracking()
                .Where(booking => booking.MemberId == member.Id && booking.Status == TrainerBookingStatus.Completed
                    && !dbContext.TrainerInvoiceItems.Any(item => item.TrainerBookingId == booking.Id))
                .GroupBy(booking => booking.TrainerProfile.SessionFee)
                .Select(group => new { Count = group.Count(), Amount = group.Count() * group.Key }).ToListAsync();
            return View(new MemberTrainerBillingViewModel
            {
                Invoices = invoices,
                OutstandingBalance = openBalances,
                UnbilledCompletedSessions = unbilled.Sum(group => group.Count),
                UnbilledCompletedAmount = unbilled.Sum(group => group.Amount)
            });
        }

        [Authorize(Roles = "User")]
        [HttpGet]
        public async Task<IActionResult> MemberDetails(int id)
        {
            var member = await userManager.GetUserAsync(User);
            if (member == null) return Challenge();
            var details = await GetInvoiceDetails(id);
            if (details == null || details.MemberId != member.Id) return NotFound();
            return View("Details", details);
        }

        private async Task<TrainerInvoiceDetailsViewModel?> GetInvoiceDetails(int id)
        {
            var invoice = await dbContext.TrainerInvoices.AsNoTracking()
                .Include(item => item.Member)
                .Include(item => item.TrainerProfile).ThenInclude(profile => profile.User)
                .Include(item => item.Items)
                .Include(item => item.Payments)
                .FirstOrDefaultAsync(item => item.Id == id);
            if (invoice == null) return null;
            var paid = invoice.Payments.Sum(payment => payment.Amount);
            return new TrainerInvoiceDetailsViewModel
            {
                Id = invoice.Id,
                MemberId = invoice.MemberId,
                InvoiceNumber = invoice.InvoiceNumber,
                MemberName = invoice.Member.FullName,
                MemberEmail = invoice.Member.Email ?? string.Empty,
                TrainerName = invoice.TrainerProfile.User.FullName,
                TrainerSpecialization = invoice.TrainerProfile.Specialization,
                PeriodStartUtc = invoice.PeriodStartUtc,
                PeriodEndUtc = invoice.PeriodEndUtc,
                PreviousOutstandingBalance = invoice.PreviousOutstandingBalance,
                SessionSubtotal = invoice.SessionSubtotal,
                TotalAmount = invoice.TotalAmount,
                AmountPaid = paid,
                OutstandingBalance = Math.Max(0, invoice.TotalAmount - paid),
                Status = invoice.Status,
                CreatedAtUtc = invoice.CreatedAtUtc,
                SentAtUtc = invoice.SentAtUtc,
                Sessions = invoice.Items.OrderBy(item => item.SessionDateUtc).Select(item => new TrainerInvoiceSessionItemViewModel
                {
                    SessionDateUtc = item.SessionDateUtc,
                    RatePerSession = item.RatePerSession,
                    Amount = item.Amount
                }).ToList(),
                Payments = invoice.Payments.OrderByDescending(payment => payment.PaidAtUtc).Select(payment => new TrainerInvoicePaymentViewModel
                {
                    Amount = payment.Amount,
                    PaidAtUtc = payment.PaidAtUtc,
                    Reference = payment.Reference,
                    Notes = payment.Notes
                }).ToList()
            };
        }
    }
}
