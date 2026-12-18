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
    [Authorize(Roles = "User")]
    public class MemberController : Controller
    {
        private const long MaxScreenshotSize = 5 * 1024 * 1024;
        private static readonly HashSet<string> AllowedScreenshotExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        };
        private static readonly HashSet<string> AllowedScreenshotContentTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "image/jpeg",
            "image/png",
            "image/webp"
        };

        private readonly AppDbContext dbContext;
        private readonly UserManager<Users> userManager;

        public MemberController(AppDbContext dbContext, UserManager<Users> userManager)
        {
            this.dbContext = dbContext;
            this.userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> MembershipPlans()
        {
            var plans = await dbContext.MembershipPlans
                .AsNoTracking()
                .OrderBy(plan => plan.DurationInDays)
                .Select(plan => new MembershipPlanListItemViewModel
                {
                    Id = plan.Id,
                    Name = plan.Name,
                    Price = plan.Price,
                    DurationInDays = plan.DurationInDays
                })
                .ToListAsync();

            return View(plans);
        }

        [HttpGet]
        public async Task<IActionResult> Trainers(
            DateTime? startDateLocal,
            DateTime? endDateLocal,
            TimeSpan? sessionTimeLocal,
            DayOfWeek[]? selectedDaysOfWeek)
        {
            var model = await BuildTrainerAvailabilityViewModel(
                startDateLocal,
                endDateLocal,
                sessionTimeLocal,
                selectedDaysOfWeek?.ToList() ?? new List<DayOfWeek>());
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BookTrainer(CreateTrainerBookingViewModel model)
        {
            var member = await userManager.GetUserAsync(User);
            if (member == null)
            {
                return Challenge();
            }

            var scheduleIsValid = TrainerBookingRules.TryGenerateSessionStartsUtc(
                model.StartDateLocal,
                model.EndDateLocal,
                model.SessionTimeLocal,
                model.SelectedDaysOfWeek,
                out var sessionStartsUtc,
                out var scheduleError);

            if (!scheduleIsValid)
            {
                ModelState.AddModelError(string.Empty, scheduleError ?? "Choose a valid recurring schedule.");
            }

            if (!ModelState.IsValid)
            {
                var invalidViewModel = await BuildTrainerAvailabilityViewModel(
                    model.StartDateLocal,
                    model.EndDateLocal,
                    model.SessionTimeLocal,
                    model.SelectedDaysOfWeek,
                    scheduleError);
                return View("Trainers", invalidViewModel);
            }

            var trainerExists = await dbContext.TrainerProfiles.AnyAsync(profile => profile.Id == model.TrainerProfileId);
            if (!trainerExists)
            {
                return NotFound();
            }

            await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var conflictFound = false;
            foreach (var startsAtUtc in sessionStartsUtc)
            {
                if (await TrainerBookingRules.OverlappingActiveBookings(dbContext, model.TrainerProfileId, startsAtUtc).AnyAsync()
                    || await TrainerBookingRules.OverlappingMemberBookings(dbContext, member.Id, startsAtUtc).AnyAsync())
                {
                    conflictFound = true;
                    break;
                }
            }

            if (conflictFound)
            {
                await transaction.RollbackAsync();
                var conflictViewModel = await BuildTrainerAvailabilityViewModel(
                    model.StartDateLocal,
                    model.EndDateLocal,
                    model.SessionTimeLocal,
                    model.SelectedDaysOfWeek,
                    "One or more selected sessions conflict with an existing booking. Choose another schedule.");
                return View("Trainers", conflictViewModel);
            }

            var seriesId = Guid.NewGuid();
            var createdAtUtc = DateTime.UtcNow;
            dbContext.TrainerBookings.AddRange(sessionStartsUtc.Select(startsAtUtc => new TrainerBooking
            {
                MemberId = member.Id,
                TrainerProfileId = model.TrainerProfileId,
                SeriesId = seriesId,
                StartsAtUtc = startsAtUtc,
                CreatedAtUtc = createdAtUtc,
                Status = TrainerBookingStatus.Pending
            }));

            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["SuccessMessage"] = $"Your request for {sessionStartsUtc.Count} trainer session(s) has been submitted.";
            return RedirectToAction(nameof(MyTrainerBookings));
        }

        [HttpGet]
        public async Task<IActionResult> MyTrainerBookings()
        {
            var member = await userManager.GetUserAsync(User);
            if (member == null)
            {
                return Challenge();
            }

            var now = DateTime.UtcNow;
            var bookings = await dbContext.TrainerBookings
                .AsNoTracking()
                .Where(booking => booking.MemberId == member.Id)
                .Include(booking => booking.TrainerProfile)
                .ThenInclude(profile => profile.User)
                .OrderByDescending(booking => booking.StartsAtUtc)
                .Select(booking => new MemberTrainerBookingListItemViewModel
                {
                    Id = booking.Id,
                    SeriesId = booking.SeriesId,
                    StartsAtUtc = booking.StartsAtUtc,
                    Status = booking.Status,
                    TrainerName = booking.TrainerProfile.User.FullName,
                    TrainerPictureUrl = booking.TrainerProfile.User.ProfilePictureUrl,
                    Specialization = booking.TrainerProfile.Specialization,
                    CanCancel = (booking.Status == TrainerBookingStatus.Pending || booking.Status == TrainerBookingStatus.Approved)
                        && booking.StartsAtUtc > now
                })
                .ToListAsync();

            var firstCancelableSeriesIds = bookings
                .Where(booking => booking.SeriesId.HasValue && booking.CanCancel)
                .GroupBy(booking => booking.SeriesId)
                .Select(group => group.Min(booking => booking.Id))
                .ToHashSet();
            foreach (var booking in bookings)
            {
                booking.IsSeriesCancelActionRow = booking.SeriesId.HasValue && firstCancelableSeriesIds.Contains(booking.Id);
            }

            return View(bookings);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelTrainerBooking(int id)
        {
            var member = await userManager.GetUserAsync(User);
            if (member == null)
            {
                return Challenge();
            }

            var booking = await dbContext.TrainerBookings
                .FirstOrDefaultAsync(item => item.Id == id && item.MemberId == member.Id);

            if (booking == null)
            {
                return NotFound();
            }

            if ((booking.Status != TrainerBookingStatus.Pending && booking.Status != TrainerBookingStatus.Approved)
                || booking.StartsAtUtc <= DateTime.UtcNow)
            {
                TempData["ErrorMessage"] = "This booking can no longer be cancelled.";
                return RedirectToAction(nameof(MyTrainerBookings));
            }

            booking.Status = TrainerBookingStatus.Cancelled;
            await dbContext.SaveChangesAsync();
            TempData["SuccessMessage"] = "Your trainer booking has been cancelled.";
            return RedirectToAction(nameof(MyTrainerBookings));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelTrainerBookingSeries(Guid seriesId)
        {
            var member = await userManager.GetUserAsync(User);
            if (member == null)
            {
                return Challenge();
            }

            var now = DateTime.UtcNow;
            var bookings = await dbContext.TrainerBookings
                .Where(booking => booking.SeriesId == seriesId
                    && booking.MemberId == member.Id
                    && (booking.Status == TrainerBookingStatus.Pending || booking.Status == TrainerBookingStatus.Approved)
                    && booking.StartsAtUtc > now)
                .ToListAsync();

            if (bookings.Count == 0)
            {
                TempData["ErrorMessage"] = "This recurring schedule has no future sessions that can be cancelled.";
                return RedirectToAction(nameof(MyTrainerBookings));
            }

            foreach (var booking in bookings)
            {
                booking.Status = TrainerBookingStatus.Cancelled;
            }

            await dbContext.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Cancelled {bookings.Count} future session(s) in this recurring schedule.";
            return RedirectToAction(nameof(MyTrainerBookings));
        }

        private async Task<TrainerAvailabilityViewModel> BuildTrainerAvailabilityViewModel(
            DateTime? startDateLocal,
            DateTime? endDateLocal,
            TimeSpan? sessionTimeLocal,
            List<DayOfWeek> selectedDays,
            string? errorOverride = null)
        {
            var scheduleIsValid = TrainerBookingRules.TryGenerateSessionStartsUtc(
                startDateLocal,
                endDateLocal,
                sessionTimeLocal,
                selectedDays,
                out var sessionStartsUtc,
                out var scheduleError);

            var bookedTrainerIds = new HashSet<int>();
            if (scheduleIsValid)
            {
                var earliestStart = sessionStartsUtc.Min().AddMinutes(-TrainerBookingRules.SessionDurationMinutes);
                var latestStart = sessionStartsUtc.Max().AddMinutes(TrainerBookingRules.SessionDurationMinutes);
                var existingBookings = await dbContext.TrainerBookings
                    .AsNoTracking()
                    .Where(booking => (booking.Status == TrainerBookingStatus.Pending || booking.Status == TrainerBookingStatus.Approved)
                        && booking.StartsAtUtc > earliestStart
                        && booking.StartsAtUtc < latestStart)
                    .Select(booking => new { booking.TrainerProfileId, booking.StartsAtUtc })
                    .ToListAsync();

                foreach (var existing in existingBookings)
                {
                    if (sessionStartsUtc.Any(start => Math.Abs((existing.StartsAtUtc - start).TotalMinutes) < TrainerBookingRules.SessionDurationMinutes))
                    {
                        bookedTrainerIds.Add(existing.TrainerProfileId);
                    }
                }
            }

            var trainers = await dbContext.TrainerProfiles
                .AsNoTracking()
                .Include(profile => profile.User)
                .OrderBy(profile => profile.User.FullName)
                .Select(profile => new TrainerAvailabilityItemViewModel
                {
                    TrainerProfileId = profile.Id,
                    FullName = profile.User.FullName,
                    ProfilePictureUrl = profile.User.ProfilePictureUrl,
                    Specialization = profile.Specialization,
                    Bio = profile.Bio,
                    ExperienceYears = profile.ExperienceYears,
                    IsAvailable = scheduleIsValid && !bookedTrainerIds.Contains(profile.Id)
                })
                .ToListAsync();

            return new TrainerAvailabilityViewModel
            {
                StartDateLocal = startDateLocal,
                EndDateLocal = endDateLocal,
                SessionTimeLocal = sessionTimeLocal,
                SelectedDaysOfWeek = selectedDays,
                IsSelectedScheduleValid = scheduleIsValid,
                ScheduledSessionCount = scheduleIsValid ? sessionStartsUtc.Count : 0,
                ScheduleError = errorOverride ?? scheduleError,
                Trainers = trainers
            };
        }

        [HttpGet]
        public async Task<IActionResult> Enroll(int planId)
        {
            var plan = await dbContext.MembershipPlans
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == planId);

            if (plan == null)
            {
                return NotFound();
            }

            return View(new CreateEnrollmentRequestViewModel
            {
                PlanId = plan.Id,
                PlanName = plan.Name,
                Price = plan.Price,
                DurationInDays = plan.DurationInDays
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Enroll(CreateEnrollmentRequestViewModel model)
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var plan = await dbContext.MembershipPlans
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == model.PlanId);

            if (plan == null)
            {
                return NotFound();
            }

            model.PlanName = plan.Name;
            model.Price = plan.Price;
            model.DurationInDays = plan.DurationInDays;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var existingRequest = await dbContext.MembershipEnrollmentRequests
                .Include(request => request.SubscriptionPayment)
                .FirstOrDefaultAsync(request => request.UserId == user.Id
                    && request.MembershipPlanId == plan.Id
                    && (request.Status == EnrollmentStatus.Pending || request.Status == EnrollmentStatus.Approved));

            if (existingRequest != null
                && existingRequest.SubscriptionPayment?.Status != PaymentStatus.Rejected)
            {
                ModelState.AddModelError(string.Empty, "You already have a pending or approved request for this plan.");
                return View(model);
            }

            if (await dbContext.SubscriptionPayments.AnyAsync(payment => payment.TransactionId == model.TransactionId.Trim()
                && (existingRequest == null || payment.Id != existingRequest.SubscriptionPayment!.Id)))
            {
                ModelState.AddModelError(nameof(model.TransactionId), "This transaction ID has already been submitted.");
                return View(model);
            }

            byte[]? screenshotData = null;
            if (model.PaymentScreenshot != null)
            {
                if (!IsValidScreenshot(model.PaymentScreenshot))
                {
                    ModelState.AddModelError(nameof(model.PaymentScreenshot), "The screenshot must be a JPG, PNG, or WEBP image smaller than 5 MB.");
                    return View(model);
                }

                screenshotData = await ReadFileAsync(model.PaymentScreenshot);
            }

            if (existingRequest != null)
            {
                var payment = existingRequest.SubscriptionPayment!;
                payment.TransactionId = model.TransactionId.Trim();
                payment.PaymentProvider = model.PaymentProvider.Trim();
                payment.SenderName = model.SenderName.Trim();
                payment.SenderPhoneNumber = model.SenderPhoneNumber.Trim();
                payment.ScreenshotData = screenshotData;
                payment.ScreenshotFileName = model.PaymentScreenshot?.FileName;
                payment.ScreenshotContentType = model.PaymentScreenshot?.ContentType;
                payment.Status = PaymentStatus.Pending;
                payment.RejectionReason = null;
                payment.ReviewedAt = null;
                payment.SubmittedAt = DateTime.UtcNow;

                await dbContext.SaveChangesAsync();
                TempData["SuccessMessage"] = "Your corrected payment details were resubmitted.";
                return RedirectToAction(nameof(Enrollments));
            }

            var enrollmentRequest = new MembershipEnrollmentRequest
            {
                UserId = user.Id,
                MembershipPlanId = plan.Id,
                RequestedAt = DateTime.UtcNow,
                Status = EnrollmentStatus.Pending,
                SubscriptionPayment = new SubscriptionPayment
                {
                    TransactionId = model.TransactionId.Trim(),
                    PaymentProvider = model.PaymentProvider.Trim(),
                    SenderName = model.SenderName.Trim(),
                    SenderPhoneNumber = model.SenderPhoneNumber.Trim(),
                    ScreenshotData = screenshotData,
                    ScreenshotFileName = model.PaymentScreenshot?.FileName,
                    ScreenshotContentType = model.PaymentScreenshot?.ContentType,
                    SubmittedAt = DateTime.UtcNow,
                    Status = PaymentStatus.Pending
                }
            };

            dbContext.MembershipEnrollmentRequests.Add(enrollmentRequest);

            await dbContext.SaveChangesAsync();
            TempData["SuccessMessage"] = "Your enrollment request was submitted.";
            return RedirectToAction(nameof(Enrollments));
        }

        [HttpGet]
        public async Task<IActionResult> Enrollments()
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var requests = await dbContext.MembershipEnrollmentRequests
                .AsNoTracking()
                .Where(request => request.UserId == user.Id)
                .Include(request => request.MembershipPlan)
                .Include(request => request.SubscriptionPayment)
                .OrderByDescending(request => request.RequestedAt)
                .Select(request => new MemberEnrollmentListItemViewModel
                {
                    Id = request.Id,
                    PlanId = request.MembershipPlanId,
                    PlanName = request.MembershipPlan.Name,
                    PlanPrice = request.MembershipPlan.Price,
                    DurationInDays = request.MembershipPlan.DurationInDays,
                    RequestedAt = request.RequestedAt,
                    Status = request.Status,
                    PaymentStatus = request.SubscriptionPayment == null ? null : request.SubscriptionPayment.Status,
                    PaymentRejectionReason = request.SubscriptionPayment == null ? null : request.SubscriptionPayment.RejectionReason,
                    IsActive = request.IsActive,
                    ActivatedAt = request.ActivatedAt,
                    ExpiresAt = request.ExpiresAt
                })
                .ToListAsync();

            return View(requests);
        }

        [HttpGet]
        public async Task<IActionResult> Shifts()
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var currentAssignment = await dbContext.ShiftAssignments
                .AsNoTracking()
                .Include(assignment => assignment.GymShift)
                .FirstOrDefaultAsync(assignment => assignment.UserId == user.Id && assignment.IsCurrent);

            var shifts = await GetShiftListAsync();
            return View(new MemberShiftOverviewViewModel
            {
                CurrentShiftName = currentAssignment?.GymShift.Name,
                CurrentStartTime = currentAssignment?.GymShift.StartTime,
                CurrentEndTime = currentAssignment?.GymShift.EndTime,
                Shifts = shifts
            });
        }

        [HttpGet]
        public async Task<IActionResult> RequestShiftChange()
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var currentAssignment = await dbContext.ShiftAssignments
                .AsNoTracking()
                .Include(assignment => assignment.GymShift)
                .FirstOrDefaultAsync(assignment => assignment.UserId == user.Id && assignment.IsCurrent);

            if (currentAssignment == null)
            {
                TempData["ErrorMessage"] = "You do not have a current shift assignment.";
                return RedirectToAction(nameof(Shifts));
            }

            return View(await BuildShiftChangeViewModel(currentAssignment));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestShiftChange(ShiftChangeRequestViewModel model)
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var currentAssignment = await dbContext.ShiftAssignments
                .Include(assignment => assignment.GymShift)
                .FirstOrDefaultAsync(assignment => assignment.UserId == user.Id && assignment.IsCurrent);
            if (currentAssignment == null)
            {
                TempData["ErrorMessage"] = "You do not have a current shift assignment.";
                return RedirectToAction(nameof(Shifts));
            }

            var requestedShift = await dbContext.GymShifts
                .AsNoTracking()
                .FirstOrDefaultAsync(shift => shift.Id == model.RequestedShiftId);
            if (requestedShift == null)
            {
                ModelState.AddModelError(nameof(model.RequestedShiftId), "The selected shift does not exist.");
            }
            else if (requestedShift.Id == currentAssignment.GymShiftId)
            {
                ModelState.AddModelError(nameof(model.RequestedShiftId), "Select a different shift.");
            }
            else
            {
                var occupiedSeats = await dbContext.ShiftAssignments
                    .CountAsync(assignment => assignment.GymShiftId == requestedShift.Id && assignment.IsCurrent);
                if (occupiedSeats >= requestedShift.MaxCapacity)
                {
                    ModelState.AddModelError(nameof(model.RequestedShiftId), "The selected shift is currently full.");
                }
            }

            var pendingRequestExists = await dbContext.ShiftChangeRequests
                .AnyAsync(request => request.UserId == user.Id && request.Status == ShiftChangeStatus.Pending);
            if (pendingRequestExists)
            {
                ModelState.AddModelError(string.Empty, "You already have a pending shift-change request.");
            }

            if (!ModelState.IsValid)
            {
                var viewModel = await BuildShiftChangeViewModel(currentAssignment);
                viewModel.RequestedShiftId = model.RequestedShiftId;
                return View(viewModel);
            }

            dbContext.ShiftChangeRequests.Add(new ShiftChangeRequest
            {
                UserId = user.Id,
                CurrentShiftId = currentAssignment.GymShiftId,
                RequestedShiftId = model.RequestedShiftId,
                RequestedAt = DateTime.UtcNow,
                Status = ShiftChangeStatus.Pending
            });

            await dbContext.SaveChangesAsync();
            TempData["SuccessMessage"] = "Your shift-change request was submitted.";
            return RedirectToAction(nameof(ShiftChangeRequests));
        }

        [HttpGet]
        public async Task<IActionResult> ShiftChangeRequests()
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var requests = await dbContext.ShiftChangeRequests
                .AsNoTracking()
                .Where(request => request.UserId == user.Id)
                .Include(request => request.CurrentShift)
                .Include(request => request.RequestedShift)
                .OrderByDescending(request => request.RequestedAt)
                .Select(request => new ShiftChangeRequestListItemViewModel
                {
                    Id = request.Id,
                    CurrentShiftName = request.CurrentShift == null ? "Not assigned" : request.CurrentShift.Name,
                    RequestedShiftName = request.RequestedShift.Name,
                    RequestedShiftId = request.RequestedShiftId,
                    Status = request.Status,
                    RequestedAt = request.RequestedAt,
                    RejectionReason = request.RejectionReason
                })
                .ToListAsync();

            return View(requests);
        }

        private async Task<List<ShiftListItemViewModel>> GetShiftListAsync()
        {
            return await dbContext.GymShifts
                .AsNoTracking()
                .OrderBy(shift => shift.StartTime)
                .Select(shift => new ShiftListItemViewModel
                {
                    Id = shift.Id,
                    Name = shift.Name,
                    StartTime = shift.StartTime,
                    EndTime = shift.EndTime,
                    MaxCapacity = shift.MaxCapacity,
                    OccupiedSeats = shift.Assignments.Count(assignment => assignment.IsCurrent)
                })
                .ToListAsync();
        }

        private async Task<ShiftChangeRequestViewModel> BuildShiftChangeViewModel(ShiftAssignment currentAssignment)
        {
            var shifts = await GetShiftListAsync();
            return new ShiftChangeRequestViewModel
            {
                CurrentShiftId = currentAssignment.GymShiftId,
                CurrentShiftName = currentAssignment.GymShift.Name,
                AvailableShifts = shifts.Where(shift => shift.Id != currentAssignment.GymShiftId && shift.AvailableSeats > 0).ToList()
            };
        }

        private static bool IsValidScreenshot(IFormFile file)
        {
            var extension = Path.GetExtension(file.FileName);
            return file.Length > 0
                && file.Length <= MaxScreenshotSize
                && AllowedScreenshotExtensions.Contains(extension)
                && AllowedScreenshotContentTypes.Contains(file.ContentType);
        }

        private static async Task<byte[]> ReadFileAsync(IFormFile file)
        {
            await using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            return stream.ToArray();
        }
    }
}
