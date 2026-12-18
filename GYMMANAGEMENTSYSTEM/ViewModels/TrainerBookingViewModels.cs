using System.ComponentModel.DataAnnotations;
using GYMMANAGEMENTSYSTEM.Models;

namespace GYMMANAGEMENTSYSTEM.ViewModels
{
    public class TrainerAvailabilityViewModel
    {
        [DataType(DataType.Date)]
        public DateTime? StartDateLocal { get; set; }

        [DataType(DataType.Date)]
        public DateTime? EndDateLocal { get; set; }

        public TimeSpan? SessionTimeLocal { get; set; }

        public List<DayOfWeek> SelectedDaysOfWeek { get; set; } = new();

        public bool IsSelectedScheduleValid { get; set; }

        public int ScheduledSessionCount { get; set; }

        public string? ScheduleError { get; set; }

        public List<TrainerAvailabilityItemViewModel> Trainers { get; set; } = new();
    }

    public class TrainerAvailabilityItemViewModel
    {
        public int TrainerProfileId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? ProfilePictureUrl { get; set; }
        public string Specialization { get; set; } = string.Empty;
        public string Bio { get; set; } = string.Empty;
        public int ExperienceYears { get; set; }
        public bool IsAvailable { get; set; }
    }

    public class CreateTrainerBookingViewModel
    {
        [Range(1, int.MaxValue)]
        public int TrainerProfileId { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime? StartDateLocal { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime? EndDateLocal { get; set; }

        [Required]
        public TimeSpan? SessionTimeLocal { get; set; }

        [MinLength(1, ErrorMessage = "Select at least one weekday.")]
        public List<DayOfWeek> SelectedDaysOfWeek { get; set; } = new();
    }

    public class MemberTrainerBookingListItemViewModel
    {
        public int Id { get; set; }
        public Guid? SeriesId { get; set; }
        public DateTime StartsAtUtc { get; set; }
        public TrainerBookingStatus Status { get; set; }
        public string TrainerName { get; set; } = string.Empty;
        public string? TrainerPictureUrl { get; set; }
        public string Specialization { get; set; } = string.Empty;
        public bool CanCancel { get; set; }
        public bool IsSeriesCancelActionRow { get; set; }
        public string? CancellationReason { get; set; }
    }

    public class TrainerBookingRequestListItemViewModel
    {
        public int Id { get; set; }
        public DateTime StartsAtUtc { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public TrainerBookingStatus Status { get; set; }
        public Guid? SeriesId { get; set; }
        public int SeriesSessionCount { get; set; }
        public bool IsSeriesActionRow { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string MemberEmail { get; set; } = string.Empty;
        public string? MemberPhone { get; set; }
        public string? CancellationReason { get; set; }
    }

    public class AdminTrainerBookingsViewModel
    {
        public List<AdminTrainerBookingListItemViewModel> Bookings { get; set; } = new();
        public List<TrainerOptionViewModel> Trainers { get; set; } = new();
        public string? Filter { get; set; }
    }

    public class AdminTrainerBookingListItemViewModel
    {
        public int Id { get; set; }
        public DateTime StartsAtUtc { get; set; }
        public TrainerBookingStatus Status { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string MemberEmail { get; set; } = string.Empty;
        public string TrainerName { get; set; } = string.Empty;
        public int TrainerProfileId { get; set; }
        public Guid? SeriesId { get; set; }
        public int SeriesSessionCount { get; set; }
        public bool IsSeriesAssignmentRow { get; set; }
        public string? CancellationReason { get; set; }
    }

    public class TrainerOptionViewModel
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
    }
}