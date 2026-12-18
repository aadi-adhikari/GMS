namespace GYMMANAGEMENTSYSTEM.Models
{
    public enum TrainerInvoiceStatus
    {
        Unbilled,
        Billed,
        PartiallyPaid,
        Paid,
        Superseded
    }

    public class TrainerInvoice
    {
        public int Id { get; set; }

        public string InvoiceNumber { get; set; } = string.Empty;

        public string MemberId { get; set; } = string.Empty;

        public Users Member { get; set; } = null!;

        public int TrainerProfileId { get; set; }

        public TrainerProfile TrainerProfile { get; set; } = null!;

        public DateTime PeriodStartUtc { get; set; }

        public DateTime PeriodEndUtc { get; set; }

        public decimal PreviousOutstandingBalance { get; set; }

        public decimal SessionSubtotal { get; set; }

        public decimal TotalAmount { get; set; }

        public TrainerInvoiceStatus Status { get; set; } = TrainerInvoiceStatus.Unbilled;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public DateTime? SentAtUtc { get; set; }

        public int? SupersededByInvoiceId { get; set; }

        public TrainerInvoice? SupersededByInvoice { get; set; }

        public ICollection<TrainerInvoiceItem> Items { get; set; } = new List<TrainerInvoiceItem>();

        public ICollection<TrainerInvoicePayment> Payments { get; set; } = new List<TrainerInvoicePayment>();
    }
}