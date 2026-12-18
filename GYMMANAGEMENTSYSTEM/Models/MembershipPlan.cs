using System.ComponentModel.DataAnnotations;

namespace GYMMANAGEMENTSYSTEM.Models
{
    public class MembershipPlan
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public int DurationInDays { get; set; }

        public ICollection<MembershipEnrollmentRequest> EnrollmentRequests { get; set; } = new List<MembershipEnrollmentRequest>();
    }
}
