using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using GYMMANAGEMENTSYSTEM.Models;

namespace GYMMANAGEMENTSYSTEM.Data
{
    public class AppDbContext : IdentityDbContext<Users>
    {
        public DbSet<TrainerProfile> TrainerProfiles { get; set; }

        public DbSet<MembershipPlan> MembershipPlans { get; set; }

        public DbSet<MembershipEnrollmentRequest> MembershipEnrollmentRequests { get; set; }

        public DbSet<SubscriptionPayment> SubscriptionPayments { get; set; }

        public DbSet<GymShift> GymShifts { get; set; }

        public DbSet<ShiftAssignment> ShiftAssignments { get; set; }

        public DbSet<ShiftChangeRequest> ShiftChangeRequests { get; set; }

        public DbSet<TrainerBooking> TrainerBookings { get; set; }

        public DbSet<TrainerInvoice> TrainerInvoices { get; set; }

        public DbSet<TrainerInvoiceItem> TrainerInvoiceItems { get; set; }

        public DbSet<TrainerInvoicePayment> TrainerInvoicePayments { get; set; }

        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Users>()
                .Property(user => user.RegisteredAt)
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Entity<TrainerProfile>()
                .HasIndex(profile => profile.UserId)
                .IsUnique();

            builder.Entity<TrainerProfile>()
                .HasOne(profile => profile.User)
                .WithOne(user => user.TrainerProfile)
                .HasForeignKey<TrainerProfile>(profile => profile.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<MembershipPlan>()
                .Property(plan => plan.Price)
                .HasPrecision(18, 2);

            builder.Entity<MembershipEnrollmentRequest>()
                .HasIndex(request => new { request.IsActive, request.ExpiresAt });

            builder.Entity<MembershipEnrollmentRequest>()
                .HasOne(request => request.User)
                .WithMany(user => user.EnrollmentRequests)
                .HasForeignKey(request => request.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<MembershipEnrollmentRequest>()
                .HasOne(request => request.MembershipPlan)
                .WithMany(plan => plan.EnrollmentRequests)
                .HasForeignKey(request => request.MembershipPlanId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<SubscriptionPayment>()
                .HasIndex(payment => payment.MembershipEnrollmentRequestId)
                .IsUnique();

            builder.Entity<SubscriptionPayment>()
                .HasOne(payment => payment.MembershipEnrollmentRequest)
                .WithOne(request => request.SubscriptionPayment)
                .HasForeignKey<SubscriptionPayment>(payment => payment.MembershipEnrollmentRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ShiftAssignment>()
                .HasIndex(assignment => assignment.UserId)
                .IsUnique()
                .HasFilter("[IsCurrent] = 1");

            builder.Entity<ShiftAssignment>()
                .HasOne(assignment => assignment.User)
                .WithMany(user => user.ShiftAssignments)
                .HasForeignKey(assignment => assignment.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ShiftAssignment>()
                .HasOne(assignment => assignment.GymShift)
                .WithMany(shift => shift.Assignments)
                .HasForeignKey(assignment => assignment.GymShiftId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ShiftChangeRequest>()
                .HasOne(request => request.User)
                .WithMany(user => user.ShiftChangeRequests)
                .HasForeignKey(request => request.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ShiftChangeRequest>()
                .HasOne(request => request.CurrentShift)
                .WithMany()
                .HasForeignKey(request => request.CurrentShiftId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ShiftChangeRequest>()
                .HasOne(request => request.RequestedShift)
                .WithMany(shift => shift.RequestedChanges)
                .HasForeignKey(request => request.RequestedShiftId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<TrainerBooking>()
                .HasIndex(booking => new { booking.TrainerProfileId, booking.StartsAtUtc });

            builder.Entity<TrainerBooking>()
                .HasIndex(booking => new { booking.MemberId, booking.StartsAtUtc });

            builder.Entity<TrainerBooking>()
                .HasIndex(booking => booking.SeriesId);

            builder.Entity<TrainerBooking>()
                .HasOne(booking => booking.Member)
                .WithMany(user => user.MemberTrainerBookings)
                .HasForeignKey(booking => booking.MemberId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<TrainerBooking>()
                .HasOne(booking => booking.TrainerProfile)
                .WithMany(profile => profile.Bookings)
                .HasForeignKey(booking => booking.TrainerProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            // CancelledByUserId is intentionally not a foreign key because
            // SQL Server rejects the additional cascade path to AspNetUsers.
            builder.Entity<TrainerBooking>()
                .Ignore(booking => booking.CancelledByUser);

            builder.Entity<TrainerProfile>()
                .Property(profile => profile.SessionFee)
                .HasPrecision(18, 2);

            builder.Entity<TrainerInvoice>()
                .HasIndex(invoice => invoice.InvoiceNumber)
                .IsUnique();

            builder.Entity<TrainerInvoice>()
                .HasIndex(invoice => new { invoice.MemberId, invoice.TrainerProfileId, invoice.Status });

            builder.Entity<TrainerInvoice>()
                .Property(invoice => invoice.PreviousOutstandingBalance)
                .HasPrecision(18, 2);

            builder.Entity<TrainerInvoice>()
                .Property(invoice => invoice.SessionSubtotal)
                .HasPrecision(18, 2);

            builder.Entity<TrainerInvoice>()
                .Property(invoice => invoice.TotalAmount)
                .HasPrecision(18, 2);

            builder.Entity<TrainerInvoice>()
                .HasOne(invoice => invoice.Member)
                .WithMany(user => user.TrainerInvoices)
                .HasForeignKey(invoice => invoice.MemberId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<TrainerInvoice>()
                .HasOne(invoice => invoice.TrainerProfile)
                .WithMany(profile => profile.Invoices)
                .HasForeignKey(invoice => invoice.TrainerProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<TrainerInvoice>()
                .HasOne(invoice => invoice.SupersededByInvoice)
                .WithMany()
                .HasForeignKey(invoice => invoice.SupersededByInvoiceId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<TrainerInvoiceItem>()
                .HasIndex(item => item.TrainerBookingId)
                .IsUnique();

            builder.Entity<TrainerInvoiceItem>()
                .Property(item => item.RatePerSession)
                .HasPrecision(18, 2);

            builder.Entity<TrainerInvoiceItem>()
                .Property(item => item.Amount)
                .HasPrecision(18, 2);

            builder.Entity<TrainerInvoiceItem>()
                .HasOne(item => item.TrainerInvoice)
                .WithMany(invoice => invoice.Items)
                .HasForeignKey(item => item.TrainerInvoiceId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<TrainerInvoiceItem>()
                .HasOne(item => item.TrainerBooking)
                .WithOne(booking => booking.InvoiceItem)
                .HasForeignKey<TrainerInvoiceItem>(item => item.TrainerBookingId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<TrainerInvoicePayment>()
                .HasIndex(payment => payment.TrainerInvoiceId);

            builder.Entity<TrainerInvoicePayment>()
                .Property(payment => payment.Amount)
                .HasPrecision(18, 2);

            builder.Entity<TrainerInvoicePayment>()
                .HasOne(payment => payment.TrainerInvoice)
                .WithMany(invoice => invoice.Payments)
                .HasForeignKey(payment => payment.TrainerInvoiceId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<TrainerInvoicePayment>()
                .HasOne<Users>()
                .WithMany()
                .HasForeignKey(payment => payment.RecordedByAdminId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
