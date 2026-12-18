using System.ComponentModel.DataAnnotations;
using GYMMANAGEMENTSYSTEM.Models;
using Microsoft.AspNetCore.Http;

namespace GYMMANAGEMENTSYSTEM.ViewModels
{
    public class MembershipPlanViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Plan name is required.")]
        [StringLength(100)]
        [Display(Name = "Plan name")]
        public string Name { get; set; } = string.Empty;

        [Range(typeof(decimal), "0.01", "100000000", ErrorMessage = "Price must be greater than zero.")]
        public decimal Price { get; set; }

        [Range(1, 3650, ErrorMessage = "Duration must be between 1 and 3650 days.")]
        [Display(Name = "Duration in days")]
        public int DurationInDays { get; set; }
    }

    public class MembershipPlanListItemViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int DurationInDays { get; set; }
    }

    public class EnrollmentRequestListItemViewModel
    {
        public int Id { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string MemberEmail { get; set; } = string.Empty;
        public string PlanName { get; set; } = string.Empty;
        public decimal PlanPrice { get; set; }
        public DateTime RequestedAt { get; set; }
        public EnrollmentStatus Status { get; set; }
        public PaymentStatus? PaymentStatus { get; set; }
        public bool IsActive { get; set; }
    }

    public class CreateEnrollmentRequestViewModel
    {
        public int PlanId { get; set; }
        public string PlanName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int DurationInDays { get; set; }

        [Required(ErrorMessage = "Transaction ID is required.")]
        [StringLength(100)]
        [Display(Name = "Transaction ID")]
        public string TransactionId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Payment provider is required.")]
        [StringLength(50)]
        [Display(Name = "Payment provider")]
        public string PaymentProvider { get; set; } = string.Empty;

        [Required(ErrorMessage = "Sender name is required.")]
        [StringLength(150)]
        [Display(Name = "Sender name")]
        public string SenderName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Sender phone number is required.")]
        [Phone]
        [StringLength(30)]
        [Display(Name = "Sender phone number")]
        public string SenderPhoneNumber { get; set; } = string.Empty;

        [Display(Name = "Payment screenshot")]
        public IFormFile? PaymentScreenshot { get; set; }
    }

    public class MemberEnrollmentListItemViewModel
    {
        public int Id { get; set; }
        public int PlanId { get; set; }
        public string PlanName { get; set; } = string.Empty;
        public decimal PlanPrice { get; set; }
        public int DurationInDays { get; set; }
        public DateTime RequestedAt { get; set; }
        public EnrollmentStatus Status { get; set; }
        public PaymentStatus? PaymentStatus { get; set; }
        public string? PaymentRejectionReason { get; set; }
        public bool IsActive { get; set; }
        public DateTime? ActivatedAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }

    public class PaymentReviewListItemViewModel
    {
        public int Id { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string MemberEmail { get; set; } = string.Empty;
        public string PlanName { get; set; } = string.Empty;
        public string TransactionId { get; set; } = string.Empty;
        public string PaymentProvider { get; set; } = string.Empty;
        public string SenderName { get; set; } = string.Empty;
        public string SenderPhoneNumber { get; set; } = string.Empty;
        public bool HasScreenshot { get; set; }
        public PaymentStatus Status { get; set; }
        public EnrollmentStatus EnrollmentStatus { get; set; }
        public string? RejectionReason { get; set; }
        public DateTime SubmittedAt { get; set; }
        public bool IsActive { get; set; }
    }

    public class RejectPaymentViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "A rejection reason is required.")]
        [StringLength(500)]
        [Display(Name = "Rejection reason")]
        public string RejectionReason { get; set; } = string.Empty;
    }
}
