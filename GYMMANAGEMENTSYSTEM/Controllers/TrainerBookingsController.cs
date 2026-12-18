using GYMMANAGEMENTSYSTEM.Data;
using GYMMANAGEMENTSYSTEM.Models;
using GYMMANAGEMENTSYSTEM.Services;
using GYMMANAGEMENTSYSTEM.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace GYMMANAGEMENTSYSTEM.Controllers
{
    [Authorize(Roles = "Trainer")]
    public class TrainerBookingsController : Controller
    {
        private readonly AppDbContext dbContext;
        private readonly UserManager<Users> userManager;
        private readonly INotificationService notificationService;

        public TrainerBookingsController(AppDbContext dbContext, UserManager<Users> userManager, INotificationService notificationService)
        {
            this.dbContext = dbContext;
            this.userManager = userManager;
            this.notificationService = notificationService;
        }

        [HttpGet]
        public async Task<IActionResult> Requests(string? filter)
        {
            var profile = await GetCurrentTrainerProfileAsync();
            if (profile == null)
            {
                return NotFound();
            }

            var requests = await TrainerBookingRules.ApplyFilter(dbContext.TrainerBookings
                .AsNoTracking()
                .Where(booking => booking.TrainerProfileId == profile.Id), filter, DateTime.UtcNow)
                .Include(booking => booking.Member)
                .Select(booking => new TrainerBookingRequestListItemViewModel
                {
                    Id = booking.Id,
                    SeriesId = booking.SeriesId,
                    StartsAtUtc = booking.StartsAtUtc,
                    CreatedAtUtc = booking.CreatedAtUtc,
                    Status = booking.Status,
                    MemberName = booking.Member.FullName,
                    MemberEmail = booking.Member.Email ?? string.Empty,
                    MemberPhone = booking.Member.PhoneNumber,
                    CancellationReason = booking.CancellationReason
                })
                .ToListAsync();
            requests = TrainerBookingRules.SortUpcomingFirst(requests, request => request.StartsAtUtc, DateTime.UtcNow);
            ViewBag.Filter = filter;

            var pendingSeriesFirstIds = requests
                .Where(request => request.SeriesId.HasValue && request.Status == TrainerBookingStatus.Pending)
                .GroupBy(request => request.SeriesId)
                .Select(group => group.Min(request => request.Id))
                .ToHashSet();
            foreach (var request in requests)
            {
                request.SeriesSessionCount = request.SeriesId.HasValue
                    ? requests.Count(item => item.SeriesId == request.SeriesId)
                    : 1;
                request.IsSeriesActionRow = !request.SeriesId.HasValue || pendingSeriesFirstIds.Contains(request.Id);
            }

            return View(requests);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Approve(int id) => ReviewRequest(id, approve: true);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Reject(int id) => ReviewRequest(id, approve: false);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id)
        {
            var profile = await GetCurrentTrainerProfileAsync();
            if (profile == null)
            {
                return NotFound();
            }

            var booking = await dbContext.TrainerBookings
                .FirstOrDefaultAsync(item => item.Id == id && item.TrainerProfileId == profile.Id);

            if (booking == null)
            {
                return NotFound();
            }

            var sessionEndUtc = booking.StartsAtUtc.AddMinutes(TrainerBookingRules.SessionDurationMinutes);
            if (booking.Status != TrainerBookingStatus.Approved || sessionEndUtc > DateTime.UtcNow)
            {
                TempData["ErrorMessage"] = "Only approved sessions that have ended can be marked completed.";
                return RedirectToAction(nameof(Requests));
            }

            booking.Status = TrainerBookingStatus.Completed;
            booking.CompletedAtUtc = DateTime.UtcNow;
            await dbContext.SaveChangesAsync();
            var member = await dbContext.Users.FirstOrDefaultAsync(user => user.Id == booking.MemberId);
            await notificationService.SendEmailAsync(member?.Email, "Training session completed", "Your trainer marked a training session as completed. It will be included in your next bill.");
            TempData["SuccessMessage"] = "The session was marked completed.";
            return RedirectToAction(nameof(Requests));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, string? reason)
        {
            var profile = await GetCurrentTrainerProfileAsync();
            if (profile == null) return NotFound();
            var booking = await dbContext.TrainerBookings
                .Include(item => item.Member)
                .FirstOrDefaultAsync(item => item.Id == id && item.TrainerProfileId == profile.Id);
            if (booking == null) return NotFound();
            if ((booking.Status != TrainerBookingStatus.Pending && booking.Status != TrainerBookingStatus.Approved)
                || booking.StartsAtUtc <= DateTime.UtcNow)
            {
                TempData["ErrorMessage"] = "Only upcoming pending or approved sessions can be cancelled.";
                return RedirectToAction(nameof(Requests));
            }
            booking.Status = TrainerBookingStatus.Cancelled;
            booking.CancelledAtUtc = DateTime.UtcNow;
            booking.CancelledByUserId = booking.TrainerProfile.UserId;
            booking.CancellationReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
            await dbContext.SaveChangesAsync();
            await notificationService.SendEmailAsync(booking.Member.Email, "Training appointment cancelled", $"Your appointment on {booking.StartsAtUtc.ToLocalTime():f} was cancelled by your trainer. Reason: {booking.CancellationReason ?? "Not provided"}.");
            TempData["SuccessMessage"] = "The appointment was cancelled.";
            return RedirectToAction(nameof(Requests));
        }

        private async Task<IActionResult> ReviewRequest(int id, bool approve)
        {
            var profile = await GetCurrentTrainerProfileAsync();
            if (profile == null)
            {
                return NotFound();
            }

            await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var booking = await dbContext.TrainerBookings
                .FirstOrDefaultAsync(item => item.Id == id && item.TrainerProfileId == profile.Id);

            if (booking == null)
            {
                return NotFound();
            }

            if (booking.Status != TrainerBookingStatus.Pending)
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "This booking request has already been reviewed.";
                return RedirectToAction(nameof(Requests));
            }

            var pendingRequests = await dbContext.TrainerBookings
                .Where(item => item.TrainerProfileId == profile.Id
                    && item.Status == TrainerBookingStatus.Pending
                    && (booking.SeriesId.HasValue ? item.SeriesId == booking.SeriesId : item.Id == booking.Id))
                .ToListAsync();

            if (approve)
            {
                foreach (var request in pendingRequests)
                {
                    if (await TrainerBookingRules.OverlappingActiveBookings(
                        dbContext,
                        profile.Id,
                        request.StartsAtUtc,
                        request.Id,
                        booking.SeriesId).AnyAsync())
                    {
                        await transaction.RollbackAsync();
                        TempData["ErrorMessage"] = "A session in this series conflicts with another booking and the series cannot be approved.";
                        return RedirectToAction(nameof(Requests));
                    }
                }
            }

            foreach (var request in pendingRequests)
            {
                request.Status = approve ? TrainerBookingStatus.Approved : TrainerBookingStatus.Rejected;
            }
            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            var member = await dbContext.Users.FirstOrDefaultAsync(user => user.Id == booking.MemberId);
            await notificationService.SendEmailAsync(
                member?.Email,
                approve ? "Training appointment approved" : "Training appointment request rejected",
                approve ? "Your trainer appointment request has been approved." : "Your trainer appointment request has been rejected.");

            TempData["SuccessMessage"] = approve
                ? $"The {(booking.SeriesId.HasValue ? "recurring series" : "booking request")} was approved."
                : $"The {(booking.SeriesId.HasValue ? "recurring series" : "booking request")} was rejected.";
            return RedirectToAction(nameof(Requests));
        }

        private async Task<TrainerProfile?> GetCurrentTrainerProfileAsync()
        {
            var trainer = await userManager.GetUserAsync(User);
            return trainer == null
                ? null
                : await dbContext.TrainerProfiles.FirstOrDefaultAsync(profile => profile.UserId == trainer.Id);
        }
    }
}