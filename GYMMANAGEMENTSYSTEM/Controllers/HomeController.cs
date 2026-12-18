using GYMMANAGEMENTSYSTEM.Data;
using GYMMANAGEMENTSYSTEM.Models;
using GYMMANAGEMENTSYSTEM.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace GYMMANAGEMENTSYSTEM.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext dbContext;
        private readonly UserManager<Users> userManager;

        public HomeController(AppDbContext dbContext, UserManager<Users> userManager)
        {
            this.dbContext = dbContext;
            this.userManager = userManager;
        }

        public IActionResult Index()
        {
            return View();
        }


        [Authorize]

        public IActionResult Privacy()
        {
            return View();
        }
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Admin()
        {
            var now = DateTime.UtcNow;
            var trendStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-5);
            var enrollmentTrend = await GetEnrollmentTrendAsync(trendStart, now);
            var paymentTrend = await GetPaymentTrendAsync(trendStart, now);
            var shiftUtilization = await GetShiftUtilizationAsync();

            var model = new AdminDashboardViewModel
            {
                TotalMembers = (await userManager.GetUsersInRoleAsync("User")).Count,
                ActiveMembers = await dbContext.MembershipEnrollmentRequests
                    .Where(request => request.IsActive && request.ExpiresAt > now)
                    .Select(request => request.UserId)
                    .Distinct()
                    .CountAsync(),
                TotalTrainers = await dbContext.TrainerProfiles.CountAsync(),
                PendingRequests = await dbContext.MembershipEnrollmentRequests
                    .CountAsync(request => request.Status == EnrollmentStatus.Pending),
                PendingPayments = await dbContext.SubscriptionPayments
                    .CountAsync(payment => payment.Status == PaymentStatus.Pending),
                VerifiedRevenue = await dbContext.SubscriptionPayments
                    .Where(payment => payment.Status == PaymentStatus.Verified)
                    .SumAsync(payment => (decimal?)payment.MembershipEnrollmentRequest.MembershipPlan.Price) ?? 0,
                EnrollmentTrend = enrollmentTrend,
                PaymentTrend = paymentTrend,
                ShiftUtilization = shiftUtilization,
                TotalShiftCapacity = shiftUtilization.Sum(shift => shift.Capacity),
                OccupiedShiftSeats = shiftUtilization.Sum(shift => shift.OccupiedSeats)
            };

            return View(model);
        }
        [Authorize(Roles = "User")]
        public new IActionResult User()
        {
            return View();
        }

        [Authorize(Roles = "Trainer")]
        public async Task<IActionResult> Trainer()
        {
            var now = DateTime.UtcNow;
            var trendStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-5);
            var currentUser = await userManager.GetUserAsync(ControllerContext.HttpContext.User);
            var profile = currentUser == null
                ? null
                : await dbContext.TrainerProfiles.AsNoTracking()
                    .FirstOrDefaultAsync(item => item.UserId == currentUser.Id);
            var shiftUtilization = await GetShiftUtilizationAsync();

            var model = new TrainerDashboardViewModel
            {
                FullName = currentUser?.FullName ?? ControllerContext.HttpContext.User.Identity?.Name ?? "Trainer",
                Specialization = profile?.Specialization ?? string.Empty,
                Bio = profile?.Bio ?? string.Empty,
                TotalMembers = (await userManager.GetUsersInRoleAsync("User")).Count,
                ActiveMembers = await dbContext.MembershipEnrollmentRequests
                    .Where(request => request.IsActive && request.ExpiresAt > now)
                    .Select(request => request.UserId)
                    .Distinct()
                    .CountAsync(),
                TotalTrainers = await dbContext.TrainerProfiles.CountAsync(),
                PendingEnrollments = await dbContext.MembershipEnrollmentRequests
                    .CountAsync(request => request.Status == EnrollmentStatus.Pending),
                EnrollmentTrend = await GetEnrollmentTrendAsync(trendStart, now),
                ShiftUtilization = shiftUtilization,
                TotalShiftCapacity = shiftUtilization.Sum(shift => shift.Capacity),
                OccupiedShiftSeats = shiftUtilization.Sum(shift => shift.OccupiedSeats)
            };

            return View(model);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        private async Task<List<DashboardTrendPointViewModel>> GetEnrollmentTrendAsync(DateTime start, DateTime end)
        {
            var monthlyCounts = await dbContext.MembershipEnrollmentRequests
                .AsNoTracking()
                .Where(request => request.RequestedAt >= start && request.RequestedAt <= end)
                .GroupBy(request => new { request.RequestedAt.Year, request.RequestedAt.Month })
                .Select(group => new
                {
                    group.Key.Year,
                    group.Key.Month,
                    Count = group.Count()
                })
                .ToListAsync();

            return Enumerable.Range(0, 6)
                .Select(offset => start.AddMonths(offset))
                .Select(month => new DashboardTrendPointViewModel
                {
                    Label = month.ToString("MMM yyyy"),
                    Count = monthlyCounts
                        .Where(item => item.Year == month.Year && item.Month == month.Month)
                        .Select(item => item.Count)
                        .FirstOrDefault()
                })
                .ToList();
        }

        private async Task<List<DashboardTrendPointViewModel>> GetPaymentTrendAsync(DateTime start, DateTime end)
        {
            var monthlyAmounts = await dbContext.SubscriptionPayments
                .AsNoTracking()
                .Where(payment => payment.Status == PaymentStatus.Verified
                    && payment.SubmittedAt >= start
                    && payment.SubmittedAt <= end)
                .GroupBy(payment => new { payment.SubmittedAt.Year, payment.SubmittedAt.Month })
                .Select(group => new
                {
                    group.Key.Year,
                    group.Key.Month,
                    Amount = group.Sum(payment => payment.MembershipEnrollmentRequest.MembershipPlan.Price)
                })
                .ToListAsync();

            return Enumerable.Range(0, 6)
                .Select(offset => start.AddMonths(offset))
                .Select(month => new DashboardTrendPointViewModel
                {
                    Label = month.ToString("MMM yyyy"),
                    Amount = monthlyAmounts
                        .Where(item => item.Year == month.Year && item.Month == month.Month)
                        .Select(item => item.Amount)
                        .FirstOrDefault()
                })
                .ToList();
        }

        private async Task<List<ShiftUtilizationViewModel>> GetShiftUtilizationAsync()
        {
            return await dbContext.GymShifts
                .AsNoTracking()
                .OrderBy(shift => shift.StartTime)
                .Select(shift => new ShiftUtilizationViewModel
                {
                    Name = shift.Name,
                    Capacity = shift.MaxCapacity,
                    OccupiedSeats = shift.Assignments.Count(assignment => assignment.IsCurrent)
                })
                .ToListAsync();
        }
    }
}
