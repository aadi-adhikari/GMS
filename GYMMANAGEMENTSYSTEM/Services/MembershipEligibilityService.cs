using GYMMANAGEMENTSYSTEM.Data;
using GYMMANAGEMENTSYSTEM.Models;
using Microsoft.EntityFrameworkCore;

namespace GYMMANAGEMENTSYSTEM.Services
{
    public interface IMembershipEligibilityService
    {
        Task<MembershipEnrollmentRequest?> GetActiveMembershipAsync(string userId, CancellationToken cancellationToken = default);
        Task<bool> HasActiveMembershipAsync(string userId, CancellationToken cancellationToken = default);
    }

    public class MembershipEligibilityService : IMembershipEligibilityService
    {
        private readonly AppDbContext dbContext;

        public MembershipEligibilityService(AppDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<MembershipEnrollmentRequest?> GetActiveMembershipAsync(
            string userId,
            CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            return await dbContext.MembershipEnrollmentRequests
                .AsNoTracking()
                .Include(request => request.MembershipPlan)
                .Where(request => request.UserId == userId
                    && request.IsActive
                    && request.ExpiresAt.HasValue
                    && request.ExpiresAt > now)
                .OrderByDescending(request => request.ExpiresAt)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<bool> HasActiveMembershipAsync(
            string userId,
            CancellationToken cancellationToken = default)
        {
            return await GetActiveMembershipAsync(userId, cancellationToken) != null;
        }
    }
}
