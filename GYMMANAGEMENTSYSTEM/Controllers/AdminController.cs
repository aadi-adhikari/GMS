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
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly AppDbContext dbContext;
        private readonly UserManager<Users> userManager;

        public AdminController(AppDbContext dbContext, UserManager<Users> userManager)
        {
            this.dbContext = dbContext;
            this.userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Trainers()
        {
            var trainers = await dbContext.TrainerProfiles
                .AsNoTracking()
                .Include(profile => profile.User)
                .OrderBy(profile => profile.User.FullName)
                .Select(profile => new TrainerListItemViewModel
                {
                    Id = profile.Id,
                    FullName = profile.User.FullName,
                    Email = profile.User.Email ?? string.Empty,
                    PhoneNumber = profile.User.PhoneNumber,
                    Specialization = profile.Specialization,
                    ExperienceYears = profile.ExperienceYears,
                    SessionFee = profile.SessionFee
                })
                .ToListAsync();

            return View(trainers);
        }

        [HttpGet]
        public IActionResult CreateTrainer()
        {
            return View(new CreateTrainerViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateTrainer(CreateTrainerViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var existingUser = await userManager.FindByEmailAsync(model.Email);
            if (existingUser != null)
            {
                ModelState.AddModelError(nameof(model.Email), "A user with this email already exists.");
                return View(model);
            }

            var user = new Users
            {
                FullName = model.FullName,
                UserName = model.Email,
                Email = model.Email,
                PhoneNumber = model.PhoneNumber,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(user, model.Password);
            if (!createResult.Succeeded)
            {
                AddIdentityErrors(createResult);
                return View(model);
            }

            var roleResult = await userManager.AddToRoleAsync(user, "Trainer");
            if (!roleResult.Succeeded)
            {
                await userManager.DeleteAsync(user);
                AddIdentityErrors(roleResult);
                return View(model);
            }

            dbContext.TrainerProfiles.Add(new TrainerProfile
            {
                UserId = user.Id,
                Specialization = model.Specialization,
                Bio = model.Bio ?? string.Empty,
                ExperienceYears = model.ExperienceYears,
                SessionFee = model.SessionFee
            });

            await dbContext.SaveChangesAsync();
            TempData["SuccessMessage"] = "Trainer created successfully.";
            return RedirectToAction(nameof(Trainers));
        }

        [HttpGet]
        public async Task<IActionResult> EditTrainer(int id)
        {
            var profile = await dbContext.TrainerProfiles
                .AsNoTracking()
                .Include(item => item.User)
                .FirstOrDefaultAsync(item => item.Id == id);

            if (profile == null)
            {
                return NotFound();
            }

            return View(new EditTrainerViewModel
            {
                Id = profile.Id,
                FullName = profile.User.FullName,
                PhoneNumber = profile.User.PhoneNumber,
                Specialization = profile.Specialization,
                Bio = profile.Bio,
                ExperienceYears = profile.ExperienceYears,
                SessionFee = profile.SessionFee
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditTrainer(EditTrainerViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var profile = await dbContext.TrainerProfiles
                .Include(item => item.User)
                .FirstOrDefaultAsync(item => item.Id == model.Id);

            if (profile == null)
            {
                return NotFound();
            }

            profile.User.FullName = model.FullName;
            profile.User.PhoneNumber = model.PhoneNumber;
            profile.Specialization = model.Specialization;
            profile.Bio = model.Bio ?? string.Empty;
            profile.ExperienceYears = model.ExperienceYears;
            profile.SessionFee = model.SessionFee;

            await dbContext.SaveChangesAsync();
            TempData["SuccessMessage"] = "Trainer updated successfully.";
            return RedirectToAction(nameof(Trainers));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteTrainer(int id)
        {
            var profile = await dbContext.TrainerProfiles
                .Include(item => item.User)
                .FirstOrDefaultAsync(item => item.Id == id);

            if (profile == null)
            {
                return NotFound();
            }

            if (await dbContext.TrainerBookings.AnyAsync(booking => booking.TrainerProfileId == profile.Id))
            {
                TempData["ErrorMessage"] = "This trainer cannot be deleted while booking history is associated with the profile.";
                return RedirectToAction(nameof(Trainers));
            }

            dbContext.TrainerProfiles.Remove(profile);
            await dbContext.SaveChangesAsync();

            var deleteResult = await userManager.DeleteAsync(profile.User);
            if (!deleteResult.Succeeded)
            {
                AddIdentityErrors(deleteResult);
                return RedirectToAction(nameof(Trainers));
            }

            TempData["SuccessMessage"] = "Trainer deleted successfully.";
            return RedirectToAction(nameof(Trainers));
        }

        [HttpGet]
        public async Task<IActionResult> TrainerBookings(string? filter)
        {
            var model = new AdminTrainerBookingsViewModel
            {
                Filter = filter,
                Trainers = await dbContext.TrainerProfiles
                    .AsNoTracking()
                    .Include(profile => profile.User)
                    .OrderBy(profile => profile.User.FullName)
                    .Select(profile => new TrainerOptionViewModel
                    {
                        Id = profile.Id,
                        FullName = profile.User.FullName
                    })
                    .ToListAsync(),
                Bookings = await TrainerBookingRules.ApplyFilter(dbContext.TrainerBookings
                    .AsNoTracking()
                    , filter, DateTime.UtcNow)
                    .Include(booking => booking.Member)
                    .Include(booking => booking.TrainerProfile)
                    .ThenInclude(profile => profile.User)
                    .Select(booking => new AdminTrainerBookingListItemViewModel
                    {
                        Id = booking.Id,
                        SeriesId = booking.SeriesId,
                        StartsAtUtc = booking.StartsAtUtc,
                        Status = booking.Status,
                        MemberName = booking.Member.FullName,
                        MemberEmail = booking.Member.Email ?? string.Empty,
                        TrainerName = booking.TrainerProfile.User.FullName,
                        TrainerProfileId = booking.TrainerProfileId,
                        CancellationReason = booking.CancellationReason
                    })
                    .ToListAsync()
            };

            var now = DateTime.UtcNow;
            model.Bookings = TrainerBookingRules.SortUpcomingFirst(model.Bookings, booking => booking.StartsAtUtc, now);
            ViewBag.Filter = filter;
            var firstActiveSeriesBookingIds = model.Bookings
                .Where(booking => booking.SeriesId.HasValue
                    && (booking.Status == TrainerBookingStatus.Pending || booking.Status == TrainerBookingStatus.Approved)
                    && booking.StartsAtUtc > now)
                .GroupBy(booking => booking.SeriesId)
                .Select(group => group.Min(booking => booking.Id))
                .ToHashSet();
            foreach (var booking in model.Bookings)
            {
                booking.SeriesSessionCount = booking.SeriesId.HasValue
                    ? model.Bookings.Count(item => item.SeriesId == booking.SeriesId)
                    : 1;
                booking.IsSeriesAssignmentRow = !booking.SeriesId.HasValue || firstActiveSeriesBookingIds.Contains(booking.Id);
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReassignTrainer(int bookingId, int trainerProfileId)
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var booking = await dbContext.TrainerBookings.FirstOrDefaultAsync(item => item.Id == bookingId);
            if (booking == null)
            {
                return NotFound();
            }

            if (booking.Status != TrainerBookingStatus.Pending && booking.Status != TrainerBookingStatus.Approved)
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "Only pending or approved future bookings can be reassigned.";
                return RedirectToAction(nameof(TrainerBookings));
            }

            if (booking.StartsAtUtc <= DateTime.UtcNow)
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "Past bookings cannot be reassigned.";
                return RedirectToAction(nameof(TrainerBookings));
            }

            if (!await dbContext.TrainerProfiles.AnyAsync(profile => profile.Id == trainerProfileId))
            {
                await transaction.RollbackAsync();
                return NotFound();
            }

            if (booking.TrainerProfileId == trainerProfileId)
            {
                await transaction.RollbackAsync();
                return RedirectToAction(nameof(TrainerBookings));
            }

            var bookingsToReassign = booking.SeriesId.HasValue
                ? await dbContext.TrainerBookings
                    .Where(item => item.SeriesId == booking.SeriesId
                        && (item.Status == TrainerBookingStatus.Pending || item.Status == TrainerBookingStatus.Approved)
                        && item.StartsAtUtc > DateTime.UtcNow)
                    .ToListAsync()
                : new List<TrainerBooking> { booking };

            foreach (var session in bookingsToReassign)
            {
                if (await TrainerBookingRules.OverlappingActiveBookings(
                    dbContext,
                    trainerProfileId,
                    session.StartsAtUtc,
                    session.Id,
                    booking.SeriesId).AnyAsync())
                {
                    await transaction.RollbackAsync();
                    TempData["ErrorMessage"] = "The selected trainer is already booked for one or more sessions in this schedule.";
                    return RedirectToAction(nameof(TrainerBookings));
                }
            }

            foreach (var session in bookingsToReassign)
            {
                session.TrainerProfileId = trainerProfileId;
            }
            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["SuccessMessage"] = $"Assigned {bookingsToReassign.Count} session(s) to the selected trainer.";
            return RedirectToAction(nameof(TrainerBookings));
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
        public IActionResult CreateMembershipPlan()
        {
            return View(new MembershipPlanViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMembershipPlan(MembershipPlanViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            dbContext.MembershipPlans.Add(new MembershipPlan
            {
                Name = model.Name.Trim(),
                Price = model.Price,
                DurationInDays = model.DurationInDays
            });

            await dbContext.SaveChangesAsync();
            TempData["SuccessMessage"] = "Membership plan created successfully.";
            return RedirectToAction(nameof(MembershipPlans));
        }

        [HttpGet]
        public async Task<IActionResult> EditMembershipPlan(int id)
        {
            var plan = await dbContext.MembershipPlans
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == id);

            if (plan == null)
            {
                return NotFound();
            }

            return View(new MembershipPlanViewModel
            {
                Id = plan.Id,
                Name = plan.Name,
                Price = plan.Price,
                DurationInDays = plan.DurationInDays
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditMembershipPlan(MembershipPlanViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var plan = await dbContext.MembershipPlans.FindAsync(model.Id);
            if (plan == null)
            {
                return NotFound();
            }

            plan.Name = model.Name.Trim();
            plan.Price = model.Price;
            plan.DurationInDays = model.DurationInDays;

            await dbContext.SaveChangesAsync();
            TempData["SuccessMessage"] = "Membership plan updated successfully.";
            return RedirectToAction(nameof(MembershipPlans));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMembershipPlan(int id)
        {
            var plan = await dbContext.MembershipPlans
                .Include(item => item.EnrollmentRequests)
                .FirstOrDefaultAsync(item => item.Id == id);

            if (plan == null)
            {
                return NotFound();
            }

            if (plan.EnrollmentRequests.Count != 0)
            {
                TempData["ErrorMessage"] = "This plan cannot be deleted because it has enrollment requests.";
                return RedirectToAction(nameof(MembershipPlans));
            }

            dbContext.MembershipPlans.Remove(plan);
            await dbContext.SaveChangesAsync();
            TempData["SuccessMessage"] = "Membership plan deleted successfully.";
            return RedirectToAction(nameof(MembershipPlans));
        }

        [HttpGet]
        public async Task<IActionResult> EnrollmentRequests()
        {
            var requests = await dbContext.MembershipEnrollmentRequests
                .AsNoTracking()
                .Include(request => request.User)
                .Include(request => request.MembershipPlan)
                .Include(request => request.SubscriptionPayment)
                .OrderByDescending(request => request.RequestedAt)
                .Select(request => new EnrollmentRequestListItemViewModel
                {
                    Id = request.Id,
                    MemberName = request.User.FullName,
                    MemberEmail = request.User.Email ?? string.Empty,
                    PlanName = request.MembershipPlan.Name,
                    PlanPrice = request.MembershipPlan.Price,
                    RequestedAt = request.RequestedAt,
                    Status = request.Status,
                    PaymentStatus = request.SubscriptionPayment == null ? null : request.SubscriptionPayment.Status,
                    IsActive = request.IsActive
                })
                .ToListAsync();

            return View(requests);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveEnrollment(int id)
        {
            var request = await dbContext.MembershipEnrollmentRequests
                .Include(item => item.MembershipPlan)
                .Include(item => item.SubscriptionPayment)
                .FirstOrDefaultAsync(item => item.Id == id);
            if (request == null)
            {
                return NotFound();
            }

            if (request.Status != EnrollmentStatus.Pending)
            {
                TempData["ErrorMessage"] = "Only pending enrollment requests can be approved.";
                return RedirectToAction(nameof(EnrollmentRequests));
            }

            request.Status = EnrollmentStatus.Approved;
            request.ReviewedAt = DateTime.UtcNow;
            TryActivateMembership(request);
            await dbContext.SaveChangesAsync();

            TempData["SuccessMessage"] = "Enrollment request approved.";
            return RedirectToAction(nameof(EnrollmentRequests));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectEnrollment(int id)
        {
            var request = await dbContext.MembershipEnrollmentRequests.FindAsync(id);
            if (request == null)
            {
                return NotFound();
            }

            if (request.Status != EnrollmentStatus.Pending)
            {
                TempData["ErrorMessage"] = "Only pending enrollment requests can be rejected.";
                return RedirectToAction(nameof(EnrollmentRequests));
            }

            request.Status = EnrollmentStatus.Rejected;
            request.ReviewedAt = DateTime.UtcNow;
            await dbContext.SaveChangesAsync();

            TempData["SuccessMessage"] = "Enrollment request rejected.";
            return RedirectToAction(nameof(EnrollmentRequests));
        }

        [HttpGet]
        public async Task<IActionResult> Payments()
        {
            var payments = await dbContext.SubscriptionPayments
                .AsNoTracking()
                .Include(payment => payment.MembershipEnrollmentRequest)
                    .ThenInclude(request => request.User)
                .Include(payment => payment.MembershipEnrollmentRequest)
                    .ThenInclude(request => request.MembershipPlan)
                .OrderByDescending(payment => payment.SubmittedAt)
                .Select(payment => new PaymentReviewListItemViewModel
                {
                    Id = payment.Id,
                    MemberName = payment.MembershipEnrollmentRequest.User.FullName,
                    MemberEmail = payment.MembershipEnrollmentRequest.User.Email ?? string.Empty,
                    PlanName = payment.MembershipEnrollmentRequest.MembershipPlan.Name,
                    TransactionId = payment.TransactionId,
                    PaymentProvider = payment.PaymentProvider,
                    SenderName = payment.SenderName,
                    SenderPhoneNumber = payment.SenderPhoneNumber,
                    HasScreenshot = payment.ScreenshotData != null && payment.ScreenshotData.Length > 0,
                    Status = payment.Status,
                    EnrollmentStatus = payment.MembershipEnrollmentRequest.Status,
                    RejectionReason = payment.RejectionReason,
                    SubmittedAt = payment.SubmittedAt,
                    IsActive = payment.MembershipEnrollmentRequest.IsActive
                })
                .ToListAsync();

            return View(payments);
        }

        [HttpGet]
        public async Task<IActionResult> PaymentScreenshot(int id)
        {
            var payment = await dbContext.SubscriptionPayments
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == id);

            if (payment?.ScreenshotData == null || payment.ScreenshotData.Length == 0)
            {
                return NotFound();
            }

            return File(
                payment.ScreenshotData,
                payment.ScreenshotContentType ?? "application/octet-stream",
                payment.ScreenshotFileName ?? "payment-screenshot");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyPayment(int id)
        {
            var payment = await dbContext.SubscriptionPayments
                .Include(item => item.MembershipEnrollmentRequest)
                    .ThenInclude(request => request.MembershipPlan)
                .FirstOrDefaultAsync(item => item.Id == id);

            if (payment == null)
            {
                return NotFound();
            }

            if (payment.Status != PaymentStatus.Pending)
            {
                TempData["ErrorMessage"] = "Only pending payments can be verified.";
                return RedirectToAction(nameof(Payments));
            }

            payment.Status = PaymentStatus.Verified;
            payment.ReviewedAt = DateTime.UtcNow;
            payment.RejectionReason = null;
            TryActivateMembership(payment.MembershipEnrollmentRequest);
            await dbContext.SaveChangesAsync();

            TempData["SuccessMessage"] = payment.MembershipEnrollmentRequest.IsActive
                ? "Payment verified and membership activated."
                : "Payment verified. Membership will activate after enrollment approval.";
            return RedirectToAction(nameof(Payments));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectPayment(RejectPaymentViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "A rejection reason is required.";
                return RedirectToAction(nameof(Payments));
            }

            var payment = await dbContext.SubscriptionPayments.FindAsync(model.Id);
            if (payment == null)
            {
                return NotFound();
            }

            if (payment.Status != PaymentStatus.Pending)
            {
                TempData["ErrorMessage"] = "Only pending payments can be rejected.";
                return RedirectToAction(nameof(Payments));
            }

            payment.Status = PaymentStatus.Rejected;
            payment.RejectionReason = model.RejectionReason.Trim();
            payment.ReviewedAt = DateTime.UtcNow;
            await dbContext.SaveChangesAsync();

            TempData["SuccessMessage"] = "Payment rejected.";
            return RedirectToAction(nameof(Payments));
        }

        [HttpGet]
        public async Task<IActionResult> Shifts()
        {
            var shifts = await dbContext.GymShifts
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

            return View(shifts);
        }

        [HttpGet]
        public IActionResult CreateShift()
        {
            return View(new GymShiftViewModel
            {
                StartTime = new TimeSpan(6, 0, 0),
                EndTime = new TimeSpan(8, 0, 0),
                MaxCapacity = 10
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateShift(GymShiftViewModel model)
        {
            ValidateShiftTimes(model);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            dbContext.GymShifts.Add(new GymShift
            {
                Name = model.Name.Trim(),
                StartTime = model.StartTime,
                EndTime = model.EndTime,
                MaxCapacity = model.MaxCapacity
            });

            await dbContext.SaveChangesAsync();
            TempData["SuccessMessage"] = "Gym shift created successfully.";
            return RedirectToAction(nameof(Shifts));
        }

        [HttpGet]
        public async Task<IActionResult> EditShift(int id)
        {
            var shift = await dbContext.GymShifts
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == id);

            if (shift == null)
            {
                return NotFound();
            }

            return View(new GymShiftViewModel
            {
                Id = shift.Id,
                Name = shift.Name,
                StartTime = shift.StartTime,
                EndTime = shift.EndTime,
                MaxCapacity = shift.MaxCapacity
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditShift(GymShiftViewModel model)
        {
            ValidateShiftTimes(model);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var shift = await dbContext.GymShifts.FindAsync(model.Id);
            if (shift == null)
            {
                return NotFound();
            }

            var occupiedSeats = await dbContext.ShiftAssignments
                .CountAsync(assignment => assignment.GymShiftId == model.Id && assignment.IsCurrent);
            if (model.MaxCapacity < occupiedSeats)
            {
                ModelState.AddModelError(nameof(model.MaxCapacity), $"Capacity cannot be less than the {occupiedSeats} occupied seats.");
                return View(model);
            }

            shift.Name = model.Name.Trim();
            shift.StartTime = model.StartTime;
            shift.EndTime = model.EndTime;
            shift.MaxCapacity = model.MaxCapacity;

            await dbContext.SaveChangesAsync();
            TempData["SuccessMessage"] = "Gym shift updated successfully.";
            return RedirectToAction(nameof(Shifts));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteShift(int id)
        {
            var shift = await dbContext.GymShifts
                .Include(item => item.Assignments)
                .Include(item => item.RequestedChanges)
                .FirstOrDefaultAsync(item => item.Id == id);

            if (shift == null)
            {
                return NotFound();
            }

            if (shift.Assignments.Count > 0 || shift.RequestedChanges.Count > 0)
            {
                TempData["ErrorMessage"] = "This shift cannot be deleted because it has assignments or change requests.";
                return RedirectToAction(nameof(Shifts));
            }

            dbContext.GymShifts.Remove(shift);
            await dbContext.SaveChangesAsync();
            TempData["SuccessMessage"] = "Gym shift deleted successfully.";
            return RedirectToAction(nameof(Shifts));
        }

        [HttpGet]
        public async Task<IActionResult> AssignMember(int id)
        {
            var model = await BuildAssignMemberViewModel(id);
            return model == null ? NotFound() : View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignMember(AssignMemberViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return await ReturnAssignMemberView(model);
            }

            await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            try
            {
                var shift = await dbContext.GymShifts.FindAsync(model.ShiftId);
                var member = await userManager.FindByIdAsync(model.UserId);
                if (shift == null || member == null || !await userManager.IsInRoleAsync(member, "User"))
                {
                    return NotFound();
                }

                var currentAssignment = await dbContext.ShiftAssignments
                    .FirstOrDefaultAsync(assignment => assignment.UserId == model.UserId && assignment.IsCurrent);

                if (currentAssignment?.GymShiftId == shift.Id)
                {
                    TempData["SuccessMessage"] = "The member is already assigned to this shift.";
                    await transaction.CommitAsync();
                    return RedirectToAction(nameof(Shifts));
                }

                var occupiedSeats = await dbContext.ShiftAssignments
                    .CountAsync(assignment => assignment.GymShiftId == shift.Id && assignment.IsCurrent);
                if (occupiedSeats >= shift.MaxCapacity)
                {
                    ModelState.AddModelError(string.Empty, "This shift is already full.");
                    await transaction.RollbackAsync();
                    return await ReturnAssignMemberView(model);
                }

                if (currentAssignment != null)
                {
                    currentAssignment.IsCurrent = false;
                }

                dbContext.ShiftAssignments.Add(new ShiftAssignment
                {
                    UserId = model.UserId,
                    GymShiftId = shift.Id,
                    AssignedAt = DateTime.UtcNow,
                    IsCurrent = true
                });

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();
                TempData["SuccessMessage"] = "Member assigned to the shift successfully.";
                return RedirectToAction(nameof(Shifts));
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();
                ModelState.AddModelError(string.Empty, "The assignment could not be completed because the shift changed. Please try again.");
                return await ReturnAssignMemberView(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> ShiftChangeRequests()
        {
            var requests = await dbContext.ShiftChangeRequests
                .AsNoTracking()
                .Include(request => request.User)
                .Include(request => request.CurrentShift)
                .Include(request => request.RequestedShift)
                .OrderByDescending(request => request.RequestedAt)
                .Select(request => new ShiftChangeRequestListItemViewModel
                {
                    Id = request.Id,
                    MemberName = request.User.FullName,
                    MemberEmail = request.User.Email ?? string.Empty,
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveShiftChange(int id)
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            try
            {
                var request = await dbContext.ShiftChangeRequests
                    .Include(item => item.RequestedShift)
                    .FirstOrDefaultAsync(item => item.Id == id);

                if (request == null)
                {
                    return NotFound();
                }

                if (request.Status != ShiftChangeStatus.Pending)
                {
                    TempData["ErrorMessage"] = "Only pending shift-change requests can be approved.";
                    await transaction.RollbackAsync();
                    return RedirectToAction(nameof(ShiftChangeRequests));
                }

                var currentAssignment = await dbContext.ShiftAssignments
                    .FirstOrDefaultAsync(assignment => assignment.UserId == request.UserId && assignment.IsCurrent);

                if (currentAssignment?.GymShiftId != request.RequestedShiftId)
                {
                    var occupiedSeats = await dbContext.ShiftAssignments
                        .CountAsync(assignment => assignment.GymShiftId == request.RequestedShiftId && assignment.IsCurrent);
                    if (occupiedSeats >= request.RequestedShift.MaxCapacity)
                    {
                        TempData["ErrorMessage"] = "The requested shift is now full.";
                        await transaction.RollbackAsync();
                        return RedirectToAction(nameof(ShiftChangeRequests));
                    }
                }

                if (currentAssignment != null)
                {
                    currentAssignment.IsCurrent = false;
                }

                if (currentAssignment?.GymShiftId != request.RequestedShiftId)
                {
                    dbContext.ShiftAssignments.Add(new ShiftAssignment
                    {
                        UserId = request.UserId,
                        GymShiftId = request.RequestedShiftId,
                        AssignedAt = DateTime.UtcNow,
                        IsCurrent = true
                    });
                }

                request.Status = ShiftChangeStatus.Approved;
                request.ReviewedAt = DateTime.UtcNow;
                request.RejectionReason = null;
                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = "Shift-change request approved.";
                return RedirectToAction(nameof(ShiftChangeRequests));
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "The shift change could not be completed because the assignment changed. Please try again.";
                return RedirectToAction(nameof(ShiftChangeRequests));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectShiftChange(RejectShiftChangeViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "A rejection reason is required.";
                return RedirectToAction(nameof(ShiftChangeRequests));
            }

            var request = await dbContext.ShiftChangeRequests.FindAsync(model.Id);
            if (request == null)
            {
                return NotFound();
            }

            if (request.Status != ShiftChangeStatus.Pending)
            {
                TempData["ErrorMessage"] = "Only pending shift-change requests can be rejected.";
                return RedirectToAction(nameof(ShiftChangeRequests));
            }

            request.Status = ShiftChangeStatus.Rejected;
            request.ReviewedAt = DateTime.UtcNow;
            request.RejectionReason = model.RejectionReason.Trim();
            await dbContext.SaveChangesAsync();

            TempData["SuccessMessage"] = "Shift-change request rejected.";
            return RedirectToAction(nameof(ShiftChangeRequests));
        }

        private async Task<AssignMemberViewModel?> BuildAssignMemberViewModel(int shiftId)
        {
            var shift = await dbContext.GymShifts
                .AsNoTracking()
                .Select(item => new
                {
                    item.Id,
                    item.Name,
                    item.MaxCapacity,
                    OccupiedSeats = item.Assignments.Count(assignment => assignment.IsCurrent)
                })
                .FirstOrDefaultAsync(item => item.Id == shiftId);

            if (shift == null)
            {
                return null;
            }

            var members = await userManager.GetUsersInRoleAsync("User");
            return new AssignMemberViewModel
            {
                ShiftId = shift.Id,
                ShiftName = shift.Name,
                MaxCapacity = shift.MaxCapacity,
                OccupiedSeats = shift.OccupiedSeats,
                Members = members
                    .OrderBy(member => member.FullName)
                    .Select(member => new MemberOptionViewModel
                    {
                        Id = member.Id,
                        FullName = member.FullName,
                        Email = member.Email ?? string.Empty
                    })
                    .ToList()
            };
        }

        private async Task<IActionResult> ReturnAssignMemberView(AssignMemberViewModel model)
        {
            var viewModel = await BuildAssignMemberViewModel(model.ShiftId);
            if (viewModel == null)
            {
                return NotFound();
            }

            viewModel.UserId = model.UserId;
            return View("AssignMember", viewModel);
        }

        private void ValidateShiftTimes(GymShiftViewModel model)
        {
            if (model.EndTime <= model.StartTime)
            {
                ModelState.AddModelError(nameof(model.EndTime), "End time must be later than start time.");
            }
        }

        private static void TryActivateMembership(MembershipEnrollmentRequest request)
        {
            if (request.IsActive
                || request.Status != EnrollmentStatus.Approved
                || request.SubscriptionPayment?.Status != PaymentStatus.Verified)
            {
                return;
            }

            var activatedAt = DateTime.UtcNow;
            request.IsActive = true;
            request.ActivatedAt = activatedAt;
            request.ExpiresAt = activatedAt.AddDays(request.MembershipPlan.DurationInDays);
        }

        private void AddIdentityErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }
    }
}
