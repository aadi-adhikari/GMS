namespace GYMMANAGEMENTSYSTEM.Models
{
    public class ShiftAssignment
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;

        public Users User { get; set; } = null!;

        public int GymShiftId { get; set; }

        public GymShift GymShift { get; set; } = null!;

        public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

        public bool IsCurrent { get; set; } = true;
    }
}
