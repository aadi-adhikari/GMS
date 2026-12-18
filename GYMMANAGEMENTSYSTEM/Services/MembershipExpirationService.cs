using GYMMANAGEMENTSYSTEM.Data;
using Microsoft.EntityFrameworkCore;

namespace GYMMANAGEMENTSYSTEM.Services
{
    public class MembershipExpirationService : BackgroundService
    {
        private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(1);
        private static readonly TimeSpan ReminderWindow = TimeSpan.FromDays(7);

        private readonly IServiceScopeFactory scopeFactory;
        private readonly ILogger<MembershipExpirationService> logger;

        public MembershipExpirationService(
            IServiceScopeFactory scopeFactory,
            ILogger<MembershipExpirationService> logger)
        {
            this.scopeFactory = scopeFactory;
            this.logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessMembershipsAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "An error occurred while processing membership expiration.");
                }

                await Task.Delay(CheckInterval, stoppingToken);
            }
        }

        private async Task ProcessMembershipsAsync(CancellationToken cancellationToken)
        {
            using var scope = scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var now = DateTime.UtcNow;

            var expiredMemberships = await dbContext.MembershipEnrollmentRequests
                .Where(request => request.IsActive
                    && request.ExpiresAt.HasValue
                    && request.ExpiresAt <= now)
                .ToListAsync(cancellationToken);

            foreach (var membership in expiredMemberships)
            {
                membership.IsActive = false;
                logger.LogInformation(
                    "Membership {MembershipId} for user {UserId} expired on {ExpiresAt}.",
                    membership.Id,
                    membership.UserId,
                    membership.ExpiresAt);
            }

            var reminderDeadline = now.Add(ReminderWindow);
            var reminderMemberships = await dbContext.MembershipEnrollmentRequests
                .Where(request => request.IsActive
                    && request.ExpiresAt > now
                    && request.ExpiresAt <= reminderDeadline
                    && request.ExpirationReminderSentAt == null)
                .ToListAsync(cancellationToken);

            foreach (var membership in reminderMemberships)
            {
                membership.ExpirationReminderSentAt = now;
                logger.LogWarning(
                    "Membership {MembershipId} for user {UserId} expires on {ExpiresAt}; renewal reminder generated.",
                    membership.Id,
                    membership.UserId,
                    membership.ExpiresAt);
            }

            if (expiredMemberships.Count > 0 || reminderMemberships.Count > 0)
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
        }
    }
}
