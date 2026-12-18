using Microsoft.AspNetCore.Identity;

namespace GYMMANAGEMENTSYSTEM.Models
{
    public class Users : IdentityUser
    {
        public string FullName { get; set; }

        public string? Gender { get; set; }

        public DateTime? DateOfBirth { get; set; }

        public string? Address { get; set; }

        public string? ProfilePictureUrl { get; set; }

        public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;

        public TrainerProfile? TrainerProfile { get; set; }

        public ICollection<MembershipEnrollmentRequest> EnrollmentRequests { get; set; } = new List<MembershipEnrollmentRequest>();

        public ICollection<ShiftAssignment> ShiftAssignments { get; set; } = new List<ShiftAssignment>();

        public ICollection<ShiftChangeRequest> ShiftChangeRequests { get; set; } = new List<ShiftChangeRequest>();

        public ICollection<TrainerBooking> MemberTrainerBookings { get; set; } = new List<TrainerBooking>();

        public ICollection<TrainerInvoice> TrainerInvoices { get; set; } = new List<TrainerInvoice>();
    }
}
