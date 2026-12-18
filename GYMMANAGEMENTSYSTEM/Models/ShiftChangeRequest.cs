namespace GYMMANAGEMENTSYSTEM.Models
{
    public enum ShiftChangeStatus
    {
        Pending,
        Approved,
        Rejected
    }

    public class ShiftChangeRequest
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;

        public Users User { get; set; } = null!;

        public int? CurrentShiftId { get; set; }

        public GymShift? CurrentShift { get; set; }

        public int RequestedShiftId { get; set; }

        public GymShift RequestedShift { get; set; } = null!;

        public DateTime RequestedAt { get; set; } = DateTime.UtcNow;

        public ShiftChangeStatus Status { get; set; } = ShiftChangeStatus.Pending;

        public DateTime? ReviewedAt { get; set; }

        public string? RejectionReason { get; set; }
    }
}
