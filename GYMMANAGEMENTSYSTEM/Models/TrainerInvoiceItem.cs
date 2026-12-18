namespace GYMMANAGEMENTSYSTEM.Models
{
    public class TrainerInvoiceItem
    {
        public int Id { get; set; }

        public int TrainerInvoiceId { get; set; }

        public TrainerInvoice TrainerInvoice { get; set; } = null!;

        public int TrainerBookingId { get; set; }

        public TrainerBooking TrainerBooking { get; set; } = null!;

        public DateTime SessionDateUtc { get; set; }

        public decimal RatePerSession { get; set; }

        public decimal Amount { get; set; }
    }
}