namespace GYMMANAGEMENTSYSTEM.Models
{
    public class TrainerProfile
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;

        public Users User { get; set; } = null!;

        public string Specialization { get; set; } = string.Empty;

        public string Bio { get; set; } = string.Empty;

        public int ExperienceYears { get; set; }

        public decimal SessionFee { get; set; }

        public ICollection<TrainerBooking> Bookings { get; set; } = new List<TrainerBooking>();

        public ICollection<TrainerInvoice> Invoices { get; set; } = new List<TrainerInvoice>();
    }
}
