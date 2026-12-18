using System.ComponentModel.DataAnnotations;

namespace GYMMANAGEMENTSYSTEM.ViewModels
{
    public class CreateTrainerViewModel
    {
        [Required(ErrorMessage = "Full name is required.")]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Phone]
        [Display(Name = "Phone number")]
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "Specialization is required.")]
        public string Specialization { get; set; } = string.Empty;

        [Range(0, 60)]
        [Display(Name = "Years of experience")]
        public int ExperienceYears { get; set; }

        [Range(typeof(decimal), "0.01", "100000")]
        [DataType(DataType.Currency)]
        [Display(Name = "Per-session fee")]
        public decimal SessionFee { get; set; }

        [Display(Name = "Biography")]
        public string? Bio { get; set; }

        [Required(ErrorMessage = "Password is required.")]
        [StringLength(100, MinimumLength = 6)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password confirmation is required.")]
        [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class EditTrainerViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Full name is required.")]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Phone]
        [Display(Name = "Phone number")]
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "Specialization is required.")]
        public string Specialization { get; set; } = string.Empty;

        [Range(0, 60)]
        [Display(Name = "Years of experience")]
        public int ExperienceYears { get; set; }

        [Range(typeof(decimal), "0.01", "100000")]
        [DataType(DataType.Currency)]
        [Display(Name = "Per-session fee")]
        public decimal SessionFee { get; set; }

        [Display(Name = "Biography")]
        public string? Bio { get; set; }
    }

    public class TrainerListItemViewModel
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string Specialization { get; set; } = string.Empty;
        public int ExperienceYears { get; set; }
        public decimal SessionFee { get; set; }
    }

    public class TrainerDashboardViewModel
    {
        public string FullName { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public string Bio { get; set; } = string.Empty;
        public int TotalMembers { get; set; }
        public int ActiveMembers { get; set; }
        public int TotalTrainers { get; set; }
        public int PendingEnrollments { get; set; }
        public int OccupiedShiftSeats { get; set; }
        public int TotalShiftCapacity { get; set; }
        public List<DashboardTrendPointViewModel> EnrollmentTrend { get; set; } = new();
        public List<ShiftUtilizationViewModel> ShiftUtilization { get; set; } = new();
    }
}
