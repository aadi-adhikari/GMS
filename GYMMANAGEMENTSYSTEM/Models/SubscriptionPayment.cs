using System.ComponentModel.DataAnnotations;

namespace GYMMANAGEMENTSYSTEM.Models
{
    public enum PaymentStatus
    {
        Pending,
        Verified,
        Rejected
    }

    public class SubscriptionPayment
    {
        public int Id { get; set; }

        public int MembershipEnrollmentRequestId { get; set; }

        public MembershipEnrollmentRequest MembershipEnrollmentRequest { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string TransactionId { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string PaymentProvider { get; set; } = string.Empty;

        [Required]
        [MaxLength(150)]
        public string SenderName { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string SenderPhoneNumber { get; set; } = string.Empty;

        public byte[]? ScreenshotData { get; set; }

        [MaxLength(100)]
        public string? ScreenshotFileName { get; set; }

        [MaxLength(100)]
        public string? ScreenshotContentType { get; set; }

        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

        [MaxLength(500)]
        public string? RejectionReason { get; set; }

        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ReviewedAt { get; set; }
    }
}
