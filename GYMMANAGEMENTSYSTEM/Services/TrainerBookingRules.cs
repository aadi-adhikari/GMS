using GYMMANAGEMENTSYSTEM.Data;
using GYMMANAGEMENTSYSTEM.Models;

namespace GYMMANAGEMENTSYSTEM.Services
{
    public static class TrainerBookingRules
    {
        public const int SessionDurationMinutes = 60;

        public static IQueryable<TrainerBooking> OverlappingActiveBookings(
            AppDbContext dbContext,
            int trainerProfileId,
            DateTime startsAtUtc,
            int? excludingBookingId = null,
            Guid? excludingSeriesId = null)
        {
            var earliestStart = startsAtUtc.AddMinutes(-SessionDurationMinutes);
            var latestStart = startsAtUtc.AddMinutes(SessionDurationMinutes);

            var query = dbContext.TrainerBookings.Where(booking =>
                booking.TrainerProfileId == trainerProfileId
                && (booking.Status == TrainerBookingStatus.Pending || booking.Status == TrainerBookingStatus.Approved)
                && booking.StartsAtUtc > earliestStart
                && booking.StartsAtUtc < latestStart);

            if (excludingBookingId.HasValue)
            {
                query = query.Where(booking => booking.Id != excludingBookingId.Value);
            }

            return excludingSeriesId.HasValue
                ? query.Where(booking => booking.SeriesId == null || booking.SeriesId != excludingSeriesId.Value)
                : query;
        }

        public static IQueryable<TrainerBooking> OverlappingMemberBookings(
            AppDbContext dbContext,
            string memberId,
            DateTime startsAtUtc,
            int? excludingBookingId = null)
        {
            var earliestStart = startsAtUtc.AddMinutes(-SessionDurationMinutes);
            var latestStart = startsAtUtc.AddMinutes(SessionDurationMinutes);

            var query = dbContext.TrainerBookings.Where(booking =>
                booking.MemberId == memberId
                && (booking.Status == TrainerBookingStatus.Pending || booking.Status == TrainerBookingStatus.Approved)
                && booking.StartsAtUtc > earliestStart
                && booking.StartsAtUtc < latestStart);

            return excludingBookingId.HasValue
                ? query.Where(booking => booking.Id != excludingBookingId.Value)
                : query;
        }

        public static IQueryable<TrainerBooking> ApplyFilter(
            IQueryable<TrainerBooking> bookings,
            string? filter,
            DateTime nowUtc)
        {
            var todayStartLocal = DateTime.SpecifyKind(DateTime.Today, DateTimeKind.Unspecified);
            var tomorrowStartLocal = DateTime.SpecifyKind(DateTime.Today.AddDays(1), DateTimeKind.Unspecified);
            var todayStartUtc = TimeZoneInfo.ConvertTimeToUtc(todayStartLocal, TimeZoneInfo.Local);
            var tomorrowStartUtc = TimeZoneInfo.ConvertTimeToUtc(tomorrowStartLocal, TimeZoneInfo.Local);

            return filter?.Trim().ToLowerInvariant() switch
            {
                "today" => bookings.Where(booking => booking.StartsAtUtc >= todayStartUtc && booking.StartsAtUtc < tomorrowStartUtc),
                "upcoming" => bookings.Where(booking => booking.StartsAtUtc >= nowUtc),
                "past" => bookings.Where(booking => booking.StartsAtUtc < nowUtc),
                "pending" => bookings.Where(booking => booking.Status == TrainerBookingStatus.Pending),
                "cancelled" => bookings.Where(booking => booking.Status == TrainerBookingStatus.Cancelled),
                _ => bookings
            };
        }

        public static List<T> SortUpcomingFirst<T>(IEnumerable<T> bookings, Func<T, DateTime> getStartUtc, DateTime nowUtc)
        {
            return bookings
                .OrderBy(booking => getStartUtc(booking) < nowUtc)
                .ThenBy(booking => getStartUtc(booking) < nowUtc
                    ? long.MaxValue - getStartUtc(booking).Ticks
                    : getStartUtc(booking).Ticks)
                .ToList();
        }

        public static bool TryGenerateSessionStartsUtc(
            DateTime? startDateLocal,
            DateTime? endDateLocal,
            TimeSpan? sessionTimeLocal,
            IReadOnlyCollection<DayOfWeek> selectedDays,
            out List<DateTime> sessionStartsUtc,
            out string? error)
        {
            sessionStartsUtc = new List<DateTime>();
            error = null;

            if (!startDateLocal.HasValue || !endDateLocal.HasValue || !sessionTimeLocal.HasValue)
            {
                error = "Choose a start date, end date, and session time.";
                return false;
            }

            var startDate = startDateLocal.Value.Date;
            var endDate = endDateLocal.Value.Date;
            if (endDate < startDate)
            {
                error = "The end date must be on or after the start date.";
                return false;
            }

            if ((endDate - startDate).TotalDays > 365)
            {
                error = "Choose a date range of one year or less.";
                return false;
            }

            if (sessionTimeLocal.Value < TimeSpan.Zero || sessionTimeLocal.Value >= TimeSpan.FromDays(1))
            {
                error = "Choose a valid session time.";
                return false;
            }

            var days = selectedDays.ToHashSet();
            if (days.Count == 0)
            {
                error = "Select at least one weekday.";
                return false;
            }

            for (var date = startDate; date <= endDate; date = date.AddDays(1))
            {
                if (!days.Contains(date.DayOfWeek))
                {
                    continue;
                }

                var localStart = DateTime.SpecifyKind(date.Add(sessionTimeLocal.Value), DateTimeKind.Unspecified);
                if (TimeZoneInfo.Local.IsInvalidTime(localStart))
                {
                    error = "The selected session time does not exist on a daylight-saving transition date.";
                    sessionStartsUtc.Clear();
                    return false;
                }

                var utcStart = DateTime.SpecifyKind(localStart, DateTimeKind.Local).ToUniversalTime();
                if (utcStart <= DateTime.UtcNow)
                {
                    error = "All recurring sessions must be scheduled in the future.";
                    sessionStartsUtc.Clear();
                    return false;
                }

                sessionStartsUtc.Add(utcStart);
            }

            if (sessionStartsUtc.Count == 0)
            {
                error = "The selected date range contains no sessions on those weekdays.";
                return false;
            }

            return true;
        }

        public static DateTime ToUtc(DateTime localDateTime)
        {
            return DateTime.SpecifyKind(localDateTime, DateTimeKind.Local).ToUniversalTime();
        }
    }
}