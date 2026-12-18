using System.ComponentModel.DataAnnotations;

namespace GYMMANAGEMENTSYSTEM.Models
{
    public enum TrainerBookingStatus
    {
        Pending,
        Approved,
        Rejected,
        Completed,
        Cancelled
    }

    public class TrainerBooking
    {
        public int Id { get; set; }

        public string MemberId { get; set; } = string.Empty;

        public Users Member { get; set; } = null!;

        public int TrainerProfileId { get; set; }

        public TrainerProfile TrainerProfile { get; set; } = null!;

        public Guid? SeriesId { get; set; }

        public DateTime StartsAtUtc { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public DateTime? CompletedAtUtc { get; set; }

        public DateTime? CancelledAtUtc { get; set; }

        [MaxLength(500)]
        public string? CancellationReason { get; set; }

        public string? CancelledByUserId { get; set; }

        public Users? CancelledByUser { get; set; }

        public TrainerInvoiceItem? InvoiceItem { get; set; }

        public TrainerBookingStatus Status { get; set; } = TrainerBookingStatus.Pending;
    }
}