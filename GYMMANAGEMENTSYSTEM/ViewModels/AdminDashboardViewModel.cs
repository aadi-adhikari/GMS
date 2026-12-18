namespace GYMMANAGEMENTSYSTEM.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalMembers { get; set; }
        public int ActiveMembers { get; set; }
        public int TotalTrainers { get; set; }
        public int PendingRequests { get; set; }
        public int PendingPayments { get; set; }
        public decimal VerifiedRevenue { get; set; }
        public int TotalShiftCapacity { get; set; }
        public int OccupiedShiftSeats { get; set; }

        public List<DashboardTrendPointViewModel> EnrollmentTrend { get; set; } = new();
        public List<DashboardTrendPointViewModel> PaymentTrend { get; set; } = new();
        public List<ShiftUtilizationViewModel> ShiftUtilization { get; set; } = new();
    }

    public class DashboardTrendPointViewModel
    {
        public string Label { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal Amount { get; set; }
    }

    public class ShiftUtilizationViewModel
    {
        public string Name { get; set; } = string.Empty;
        public int OccupiedSeats { get; set; }
        public int Capacity { get; set; }
        public int AvailableSeats => Math.Max(0, Capacity - OccupiedSeats);
        public int UtilizationPercentage => Capacity == 0 ? 0 : (int)Math.Round((double)OccupiedSeats / Capacity * 100);
    }
}
