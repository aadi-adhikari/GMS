using System.ComponentModel.DataAnnotations;
using GYMMANAGEMENTSYSTEM.Models;

namespace GYMMANAGEMENTSYSTEM.ViewModels
{
    public class GymShiftViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Shift name is required.")]
        [StringLength(100)]
        [Display(Name = "Shift name")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Start time is required.")]
        [DataType(DataType.Time)]
        [Display(Name = "Start time")]
        public TimeSpan StartTime { get; set; }

        [Required(ErrorMessage = "End time is required.")]
        [DataType(DataType.Time)]
        [Display(Name = "End time")]
        public TimeSpan EndTime { get; set; }

        [Range(1, 100000, ErrorMessage = "Capacity must be greater than zero.")]
        [Display(Name = "Maximum capacity")]
        public int MaxCapacity { get; set; }
    }

    public class ShiftListItemViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int MaxCapacity { get; set; }
        public int OccupiedSeats { get; set; }
        public int AvailableSeats => Math.Max(0, MaxCapacity - OccupiedSeats);
    }

    public class MemberOptionViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    public class AssignMemberViewModel
    {
        public int ShiftId { get; set; }
        public string ShiftName { get; set; } = string.Empty;
        public int MaxCapacity { get; set; }
        public int OccupiedSeats { get; set; }

        [Required(ErrorMessage = "Select a member.")]
        [Display(Name = "Member")]
        public string UserId { get; set; } = string.Empty;

        public IEnumerable<MemberOptionViewModel> Members { get; set; } = Enumerable.Empty<MemberOptionViewModel>();
    }

    public class ShiftChangeRequestViewModel
    {
        public int CurrentShiftId { get; set; }
        public string CurrentShiftName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Select a shift.")]
        [Display(Name = "Requested shift")]
        public int RequestedShiftId { get; set; }

        public IEnumerable<ShiftListItemViewModel> AvailableShifts { get; set; } = Enumerable.Empty<ShiftListItemViewModel>();
    }

    public class MemberShiftOverviewViewModel
    {
        public string? CurrentShiftName { get; set; }
        public TimeSpan? CurrentStartTime { get; set; }
        public TimeSpan? CurrentEndTime { get; set; }
        public IEnumerable<ShiftListItemViewModel> Shifts { get; set; } = Enumerable.Empty<ShiftListItemViewModel>();
    }

    public class ShiftChangeRequestListItemViewModel
    {
        public int Id { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string MemberEmail { get; set; } = string.Empty;
        public string CurrentShiftName { get; set; } = "Not assigned";
        public string RequestedShiftName { get; set; } = string.Empty;
        public int RequestedShiftId { get; set; }
        public ShiftChangeStatus Status { get; set; }
        public DateTime RequestedAt { get; set; }
        public string? RejectionReason { get; set; }
    }

    public class RejectShiftChangeViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "A rejection reason is required.")]
        [StringLength(500)]
        [Display(Name = "Rejection reason")]
        public string RejectionReason { get; set; } = string.Empty;
    }
}
