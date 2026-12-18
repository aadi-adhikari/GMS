using System.ComponentModel.DataAnnotations;

namespace GYMMANAGEMENTSYSTEM.Models
{
    public class GymShift
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }

        public int MaxCapacity { get; set; }

        public ICollection<ShiftAssignment> Assignments { get; set; } = new List<ShiftAssignment>();

        public ICollection<ShiftChangeRequest> RequestedChanges { get; set; } = new List<ShiftChangeRequest>();
    }
}
