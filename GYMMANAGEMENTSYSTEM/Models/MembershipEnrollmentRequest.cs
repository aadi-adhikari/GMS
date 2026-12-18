namespace GYMMANAGEMENTSYSTEM.Models
{
    public enum EnrollmentStatus
    {
        Pending,
        Approved,
        Rejected
    }

    public class MembershipEnrollmentRequest
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;

        public Users User { get; set; } = null!;

        public int MembershipPlanId { get; set; }

        public MembershipPlan MembershipPlan { get; set; } = null!;

        public SubscriptionPayment? SubscriptionPayment { get; set; }

        public DateTime RequestedAt { get; set; } = DateTime.UtcNow;

        public EnrollmentStatus Status { get; set; } = EnrollmentStatus.Pending;

        public DateTime? ReviewedAt { get; set; }

        public string? AdminNotes { get; set; }

        public bool IsActive { get; set; }

        public DateTime? ActivatedAt { get; set; }

        public DateTime? ExpiresAt { get; set; }

        public DateTime? ExpirationReminderSentAt { get; set; }
    }
}
