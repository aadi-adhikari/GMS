using System.ComponentModel.DataAnnotations;

namespace GYMMANAGEMENTSYSTEM.ViewModels
{
    public class ProfileViewModel
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(120)]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

        [Phone]
        [StringLength(32)]
        [Display(Name = "Phone number")]
        public string? PhoneNumber { get; set; }

        [StringLength(30)]
        public string? Gender { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Date of birth")]
        public DateTime? DateOfBirth { get; set; }

        [StringLength(300)]
        public string? Address { get; set; }

        public IFormFile? ProfilePicture { get; set; }

        public bool RemoveProfilePicture { get; set; }
    }
}