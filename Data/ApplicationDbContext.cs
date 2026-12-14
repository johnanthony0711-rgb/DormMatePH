
using DormMatePH.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DormMatePH.Data
{
    public class ApplicationDbContext : IdentityDbContext<User>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Household> Households => Set<Household>();

        public DbSet<UtilityBill> UtilityBills => Set<UtilityBill>();
        public DbSet<MaintenanceReport> MaintenanceReports
    => Set<MaintenanceReport>();

        public DbSet<UtilitySplit> UtilitySplits => Set<UtilitySplit>();

        public DbSet<PresenceRecord> PresenceRecords => Set<PresenceRecord>();

        public DbSet<Chore> Chores => Set<Chore>();

        public DbSet<ChoreAssignment> ChoreAssignments => Set<ChoreAssignment>();

        public DbSet<IOUEntry> IOUEntries => Set<IOUEntry>();

        public DbSet<IOUSplit> IOUSplits => Set<IOUSplit>();

        public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<UtilityBill>()
                .Property(x => x.TotalAmount)
                .HasPrecision(18, 2);

            builder.Entity<Household>()
                .HasIndex(h => h.InviteCode)
                .IsUnique();

            builder.Entity<Household>()
                .Property(h => h.InviteCode)
                .HasMaxLength(20)
                .IsRequired();

            builder.Entity<Household>()
                .Property(h => h.HouseholdName)
                .HasMaxLength(100)
                .IsRequired();

            builder.Entity<User>()
                .HasOne(u => u.Household)
                .WithMany(h => h.Members)
                .HasForeignKey(u => u.HouseholdId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Household>()
                .HasOne(h => h.CreatedByUser)
                .WithMany()
                .HasForeignKey(h => h.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<MaintenanceReport>(entity =>
            {
                entity.HasOne(r => r.Household)
                    .WithMany()
                    .HasForeignKey(r => r.HouseholdId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(r => r.ReportedByUser)
                    .WithMany()
                    .HasForeignKey(r => r.ReportedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.Property(r => r.Title)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(r => r.Description)
                    .HasMaxLength(1000)
                    .IsRequired();
            });

            builder.Entity<Household>(entity =>
            {
                entity.HasKey(h => h.Id);

                entity.HasIndex(h => h.InviteCode)
                    .IsUnique();

                entity.Property(h => h.HouseholdName)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(h => h.InviteCode)
                    .HasMaxLength(12)
                    .IsRequired();

                entity.HasOne(h => h.CreatedByUser)
                    .WithMany()
                    .HasForeignKey(h => h.CreatedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<User>(entity =>
            {
                entity.Property(u => u.FullName)
                    .HasMaxLength(120)
                    .IsRequired();

                entity.HasOne(u => u.Household)
                    .WithMany(h => h.Members)
                    .HasForeignKey(u => u.HouseholdId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            builder.Entity<UtilityBill>(entity =>
            {
                entity.HasOne(b => b.Household)
                    .WithMany(h => h.UtilityBills)
                    .HasForeignKey(b => b.HouseholdId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.Property(b => b.TotalAmount)
                    .HasPrecision(18, 2);
            });

            builder.Entity<UtilitySplit>(entity =>
            {
                entity.HasOne(s => s.UtilityBill)
                    .WithMany(b => b.UtilitySplits)
                    .HasForeignKey(s => s.UtilityBillId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(s => s.User)
                    .WithMany()
                    .HasForeignKey(s => s.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(s => new
                {
                    s.UtilityBillId,
                    s.UserId
                }).IsUnique();

                entity.Property(s => s.ComputedShare)
                    .HasPrecision(18, 2);
            });

            builder.Entity<PresenceRecord>(entity =>
            {
                entity.HasOne(p => p.User)
                    .WithMany()
                    .HasForeignKey(p => p.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(p => new
                {
                    p.UserId,
                    p.StartDate,
                    p.EndDate
                });
            });

            builder.Entity<Chore>(entity =>
            {
                entity.HasOne(c => c.Household)
                    .WithMany(h => h.Chores)
                    .HasForeignKey(c => c.HouseholdId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<ChoreAssignment>(entity =>
            {
                entity.HasOne(a => a.Chore)
                    .WithMany(c => c.Assignments)
                    .HasForeignKey(a => a.ChoreId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(a => a.User)
                    .WithMany()
                    .HasForeignKey(a => a.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(a => new
                {
                    a.ChoreId,
                    a.UserId
                }).IsUnique();
            });

            builder.Entity<IOUEntry>(entity =>
            {
                entity.HasOne(i => i.Household)
                    .WithMany(h => h.IOUEntries)
                    .HasForeignKey(i => i.HouseholdId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(i => i.Payer)
                    .WithMany()
                    .HasForeignKey(i => i.PayerUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.Property(i => i.TotalAmountPaid)
                    .HasPrecision(18, 2);
            });

            builder.Entity<IOUSplit>(entity =>
            {
                entity.HasOne(s => s.IOUEntry)
                    .WithMany(i => i.Splits)
                    .HasForeignKey(s => s.IOUEntryId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(s => s.User)
                    .WithMany()
                    .HasForeignKey(s => s.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(s => new
                {
                    s.IOUEntryId,
                    s.UserId
                }).IsUnique();

                entity.Property(s => s.SplitAmount)
                    .HasPrecision(18, 2);
            });

            builder.Entity<ChecklistItem>(entity =>
            {
                entity.HasOne(c => c.Household)
                    .WithMany(h => h.ChecklistItems)
                    .HasForeignKey(c => c.HouseholdId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}




