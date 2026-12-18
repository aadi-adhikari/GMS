using System.ComponentModel.DataAnnotations;
using GYMMANAGEMENTSYSTEM.Models;

namespace GYMMANAGEMENTSYSTEM.ViewModels
{
    public class TrainerBillingOverviewViewModel
    {
        public List<TrainerBillingAccountViewModel> Accounts { get; set; } = new();
        public List<TrainerInvoiceListItemViewModel> Invoices { get; set; } = new();
    }

    public class TrainerBillingAccountViewModel
    {
        public string MemberId { get; set; } = string.Empty;
        public string MemberName { get; set; } = string.Empty;
        public string MemberEmail { get; set; } = string.Empty;
        public int TrainerProfileId { get; set; }
        public string TrainerName { get; set; } = string.Empty;
        public decimal SessionFee { get; set; }
        public int UnbilledSessionCount { get; set; }
        public decimal UnbilledAmount { get; set; }
        public decimal OutstandingBalance { get; set; }
    }

    public class TrainerInvoiceListItemViewModel
    {
        public int Id { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public string MemberName { get; set; } = string.Empty;
        public string MemberEmail { get; set; } = string.Empty;
        public string TrainerName { get; set; } = string.Empty;
        public DateTime PeriodStartUtc { get; set; }
        public DateTime PeriodEndUtc { get; set; }
        public decimal PreviousOutstandingBalance { get; set; }
        public decimal SessionSubtotal { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal AmountPaid { get; set; }
        public decimal OutstandingBalance { get; set; }
        public TrainerInvoiceStatus Status { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? SentAtUtc { get; set; }
    }

    public class GenerateTrainerInvoiceViewModel
    {
        [Required]
        public string MemberId { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int TrainerProfileId { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime? PeriodStartLocal { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime? PeriodEndLocal { get; set; }
    }

    public class RecordTrainerInvoicePaymentViewModel
    {
        [Range(1, int.MaxValue)]
        public int InvoiceId { get; set; }

        [Range(typeof(decimal), "0.01", "10000000")]
        public decimal Amount { get; set; }

        [StringLength(100)]
        public string? Reference { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }
    }

    public class TrainerInvoiceDetailsViewModel
    {
        public int Id { get; set; }
        public string MemberId { get; set; } = string.Empty;
        public string InvoiceNumber { get; set; } = string.Empty;
        public string MemberName { get; set; } = string.Empty;
        public string MemberEmail { get; set; } = string.Empty;
        public string TrainerName { get; set; } = string.Empty;
        public string TrainerSpecialization { get; set; } = string.Empty;
        public DateTime PeriodStartUtc { get; set; }
        public DateTime PeriodEndUtc { get; set; }
        public decimal PreviousOutstandingBalance { get; set; }
        public decimal SessionSubtotal { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal AmountPaid { get; set; }
        public decimal OutstandingBalance { get; set; }
        public TrainerInvoiceStatus Status { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? SentAtUtc { get; set; }
        public List<TrainerInvoiceSessionItemViewModel> Sessions { get; set; } = new();
        public List<TrainerInvoicePaymentViewModel> Payments { get; set; } = new();
    }

    public class TrainerInvoiceSessionItemViewModel
    {
        public DateTime SessionDateUtc { get; set; }
        public decimal RatePerSession { get; set; }
        public decimal Amount { get; set; }
    }

    public class TrainerInvoicePaymentViewModel
    {
        public decimal Amount { get; set; }
        public DateTime PaidAtUtc { get; set; }
        public string? Reference { get; set; }
        public string? Notes { get; set; }
    }

    public class TrainerSessionOverviewViewModel
    {
        public List<TrainerMemberSessionsViewModel> Members { get; set; } = new();
    }

    public class TrainerMemberSessionsViewModel
    {
        public string MemberId { get; set; } = string.Empty;
        public string MemberName { get; set; } = string.Empty;
        public string MemberEmail { get; set; } = string.Empty;
        public int TotalScheduledSessions { get; set; }
        public int CompletedSessions { get; set; }
        public int CancelledSessions { get; set; }
        public int? RemainingSessions { get; set; }
        public List<TrainerSessionHistoryItemViewModel> Sessions { get; set; } = new();
    }

    public class TrainerSessionHistoryItemViewModel
    {
        public DateTime StartsAtUtc { get; set; }
        public TrainerBookingStatus Status { get; set; }
        public DateTime? CompletedAtUtc { get; set; }
        public DateTime? CancelledAtUtc { get; set; }
        public string? CancellationReason { get; set; }
    }

    public class MemberTrainerBillingViewModel
    {
        public List<TrainerInvoiceListItemViewModel> Invoices { get; set; } = new();
        public decimal OutstandingBalance { get; set; }
        public decimal UnbilledCompletedAmount { get; set; }
        public int UnbilledCompletedSessions { get; set; }
    }
}
