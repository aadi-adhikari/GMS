using System.ComponentModel.DataAnnotations;

namespace GYMMANAGEMENTSYSTEM.Models
{
    public class TrainerInvoicePayment
    {
        public int Id { get; set; }

        public int TrainerInvoiceId { get; set; }

        public TrainerInvoice TrainerInvoice { get; set; } = null!;

        public decimal Amount { get; set; }

        public DateTime PaidAtUtc { get; set; } = DateTime.UtcNow;

        [MaxLength(100)]
        public string? Reference { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        public string? RecordedByAdminId { get; set; }
    }
}