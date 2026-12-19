using Microsoft.EntityFrameworkCore;
using VCIIAMS.Web.Models;

namespace VCIIAMS.Web.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Core DbSets
        public DbSet<Department> Departments { get; set; }
        public DbSet<AuthenticationUser> Users { get; set; }
        public DbSet<AppRole> Roles { get; set; }
        public DbSet<UserRole> UserRoles { get; set; }
        public DbSet<Permission> Permissions { get; set; }
        public DbSet<RolePermission> RolePermissions { get; set; }
        public DbSet<RoleAccessRequest> RoleAccessRequests { get; set; }
        public DbSet<RoleAssignmentAudit> RoleAssignmentAudits { get; set; }

        // Accounting DbSets
        public DbSet<AccountType> AccountTypes { get; set; }
        public DbSet<ChartOfAccount> ChartOfAccounts { get; set; }
        public DbSet<FiscalYear> FiscalYears { get; set; }
        public DbSet<FiscalPeriod> FiscalPeriods { get; set; }
        public DbSet<AccountBalance> AccountBalances { get; set; }

        // General Ledger / Journal Entry DbSets
        public DbSet<JournalEntryType> JournalEntryTypes { get; set; }
        public DbSet<JournalEntry> JournalEntries { get; set; }
        public DbSet<JournalEntryLine> JournalEntryLines { get; set; }
        public DbSet<TrialBalanceSnapshot> TrialBalanceSnapshots { get; set; }
        public DbSet<TrialBalanceSnapshotAccount> TrialBalanceSnapshotAccounts { get; set; }
        public DbSet<TrialBalanceSnapshotDetail> TrialBalanceSnapshotDetails { get; set; }
        public DbSet<TrialBalanceSnapshotApproval> TrialBalanceSnapshotApprovals { get; set; }
        public DbSet<TrialBalanceSnapshotSequence> TrialBalanceSnapshotSequences { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<AuthenticationUser>(entity =>
            {
                entity.ToTable("Users");
                entity.HasKey(e => e.UserId);
            });

            modelBuilder.Entity<TrialBalanceSnapshotSequence>(entity =>
            {
                entity.ToTable("TrialBalanceSnapshotSequences");
                entity.HasKey(e => e.AsOfDate);
                entity.Property(e => e.AsOfDate).HasColumnType("date");
            });
            modelBuilder.Entity<TrialBalanceSnapshot>(entity =>
            {
                entity.ToTable("TrialBalanceSnapshots");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.AsOfDate).HasColumnType("date");
                entity.HasIndex(e => new { e.AsOfDate, e.Version }).IsUnique();
                entity.HasMany(e => e.Accounts).WithOne().HasForeignKey(e => e.SnapshotId);
                entity.HasOne(e => e.Approval).WithOne().HasForeignKey<TrialBalanceSnapshotApproval>(e => e.SnapshotId);
            });
            modelBuilder.Entity<TrialBalanceSnapshotAccount>(entity =>
            {
                entity.ToTable("TrialBalanceSnapshotAccounts");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.NetBalance).HasColumnType("decimal(18,2)");
                entity.HasMany(e => e.Details).WithOne().HasForeignKey(e => e.SnapshotAccountId);
            });
            modelBuilder.Entity<TrialBalanceSnapshotDetail>(entity =>
            {
                entity.ToTable("TrialBalanceSnapshotDetails");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.EntryDate).HasColumnType("date");
                entity.Property(e => e.DebitAmount).HasColumnType("decimal(18,2)");
                entity.Property(e => e.CreditAmount).HasColumnType("decimal(18,2)");
            });
            modelBuilder.Entity<TrialBalanceSnapshotApproval>(entity =>
            {
                entity.ToTable("TrialBalanceSnapshotApprovals");
                entity.HasKey(e => e.SnapshotId);
            });

            modelBuilder.Entity<AppRole>(entity =>
            {
                entity.ToTable("Roles");
                entity.HasKey(e => e.RoleId);
                entity.Property(e => e.RoleName).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Description).HasMaxLength(255);
                entity.HasIndex(e => e.RoleName).IsUnique();
            });

            modelBuilder.Entity<UserRole>(entity =>
            {
                entity.ToTable("UserRoles");
                entity.HasKey(e => e.UserRoleId);
                entity.Property(e => e.AssignedBy).IsRequired().HasMaxLength(100);
                entity.HasIndex(e => new { e.UserId, e.RoleId }).IsUnique();
                entity.HasOne<AuthenticationUser>()
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne<AppRole>()
                    .WithMany()
                    .HasForeignKey(e => e.RoleId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Permission>(entity =>
            {
                entity.ToTable("Permissions");
                entity.HasKey(e => e.PermissionId);
                entity.Property(e => e.PermissionCode).IsRequired().HasMaxLength(50);
                entity.Property(e => e.PermissionName).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Module).IsRequired().HasMaxLength(50);
                entity.Property(e => e.ActionType).IsRequired().HasMaxLength(20);
                entity.Property(e => e.Description).HasMaxLength(255);
                entity.HasIndex(e => e.PermissionCode).IsUnique();
            });

            modelBuilder.Entity<RolePermission>(entity =>
            {
                entity.ToTable("RolePermissions");
                entity.HasKey(e => e.RolePermissionId);
                entity.Property(e => e.AssignedBy).IsRequired().HasMaxLength(100);
                entity.HasIndex(e => new { e.RoleId, e.PermissionId }).IsUnique();
                entity.HasOne<AppRole>()
                    .WithMany()
                    .HasForeignKey(e => e.RoleId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne<Permission>()
                    .WithMany()
                    .HasForeignKey(e => e.PermissionId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<RoleAccessRequest>(entity =>
            {
                entity.ToTable("RoleAccessRequests");
                entity.HasKey(e => e.RoleAccessRequestId);
                entity.Property(e => e.Reason).IsRequired().HasMaxLength(500);
                entity.Property(e => e.Status).IsRequired().HasMaxLength(20);
                entity.Property(e => e.ReviewComment).HasMaxLength(500);
                entity.HasIndex(e => new { e.UserId, e.Status });
                entity.HasIndex(e => new { e.RoleId, e.Status });
                entity.HasOne<AuthenticationUser>()
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<AppRole>()
                    .WithMany()
                    .HasForeignKey(e => e.RoleId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<AuthenticationUser>()
                    .WithMany()
                    .HasForeignKey(e => e.ReviewedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<RoleAssignmentAudit>(entity =>
            {
                entity.ToTable("RoleAssignmentAudit");
                entity.HasKey(e => e.RoleAssignmentAuditId);
                entity.Property(e => e.Action).HasColumnName("ActionType").IsRequired().HasMaxLength(20);
                entity.Property(e => e.Reason).IsRequired().HasMaxLength(500);
                entity.HasIndex(e => new { e.UserId, e.ChangedDate });
                entity.HasOne<AuthenticationUser>()
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<AppRole>()
                    .WithMany()
                    .HasForeignKey(e => e.RoleId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<AuthenticationUser>()
                    .WithMany()
                    .HasForeignKey(e => e.ChangedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ChartOfAccounts configuration
            modelBuilder.Entity<ChartOfAccount>(entity =>
            {
                entity.ToTable("ChartOfAccounts");
                entity.HasKey(e => e.AccountId);

                entity.Property(e => e.AccountCode)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.AccountName)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(e => e.OpeningBalance)
                    .HasColumnType("decimal(18,2)");

                entity.HasOne(e => e.AccountType)
                    .WithMany(at => at.ChartOfAccounts)
                    .HasForeignKey(e => e.AccountTypeId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.ParentAccount)
                    .WithMany(p => p.ChildAccounts)
                    .HasForeignKey(e => e.ParentAccountId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.AccountCode).IsUnique();
            });

            // AccountTypes configuration
            modelBuilder.Entity<AccountType>(entity =>
            {
                entity.ToTable("AccountTypes");
                entity.HasKey(e => e.AccountTypeId);

                entity.Property(e => e.TypeCode)
                    .IsRequired()
                    .HasMaxLength(20);

                entity.HasIndex(e => e.TypeCode).IsUnique();
            });

            // FiscalYears configuration
            modelBuilder.Entity<FiscalYear>(entity =>
            {
                entity.ToTable("FiscalYears");
                entity.HasKey(e => e.FiscalYearId);

                entity.Property(e => e.FiscalYearCode)
                    .IsRequired()
                    .HasMaxLength(20);

                entity.HasIndex(e => e.FiscalYearCode).IsUnique();
            });

            // FiscalPeriods configuration
            modelBuilder.Entity<FiscalPeriod>(entity =>
            {
                entity.ToTable("FiscalPeriods");
                entity.HasKey(e => e.FiscalPeriodId);

                entity.Property(e => e.PeriodCode)
                    .IsRequired()
                    .HasMaxLength(20);

                entity.HasOne(e => e.FiscalYear)
                    .WithMany(fy => fy.FiscalPeriods)
                    .HasForeignKey(e => e.FiscalYearId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => new { e.FiscalYearId, e.PeriodCode }).IsUnique();
            });

            // Departments configuration
            modelBuilder.Entity<Department>(entity =>
            {
                entity.ToTable("Departments");
                entity.HasKey(e => e.DepartmentId);
                entity.Property(e => e.DepartmentCode).IsRequired().HasMaxLength(20);
                entity.Property(e => e.DepartmentName).IsRequired().HasMaxLength(100);
                entity.HasIndex(e => e.DepartmentCode).IsUnique();
            });

            // AccountBalances configuration
            modelBuilder.Entity<AccountBalance>(entity =>
            {
                entity.ToTable("AccountBalances");
                entity.HasKey(e => e.AccountBalanceId);
                entity.Property(e => e.OpeningBalance).HasColumnType("decimal(18,2)");
                entity.Property(e => e.DebitAmount).HasColumnType("decimal(18,2)");
                entity.Property(e => e.CreditAmount).HasColumnType("decimal(18,2)");
                entity.Property(e => e.ClosingBalance).HasColumnType("decimal(18,2)");

                entity.HasOne(e => e.Account)
                    .WithMany()
                    .HasForeignKey(e => e.AccountId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.FiscalPeriod)
                    .WithMany()
                    .HasForeignKey(e => e.FiscalPeriodId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => new { e.AccountId, e.FiscalPeriodId }).IsUnique();
            });

            // JournalEntryTypes configuration
            modelBuilder.Entity<JournalEntryType>(entity =>
            {
                entity.ToTable("JournalEntryTypes");
                entity.HasKey(e => e.JournalEntryTypeId);
                entity.Property(e => e.TypeCode).IsRequired().HasMaxLength(20);
                entity.Property(e => e.TypeName).IsRequired().HasMaxLength(100);
                entity.HasIndex(e => e.TypeCode).IsUnique();
            });

            // JournalEntries configuration
            modelBuilder.Entity<JournalEntry>(entity =>
            {
                entity.ToTable("JournalEntries");
                entity.HasKey(e => e.JournalEntryId);
                entity.Property(e => e.JournalNumber).IsRequired().HasMaxLength(30);
                entity.Property(e => e.Description).IsRequired().HasMaxLength(500);
                entity.Property(e => e.TotalDebit).HasColumnType("decimal(18,2)");
                entity.Property(e => e.TotalCredit).HasColumnType("decimal(18,2)");

                entity.HasOne(e => e.FiscalPeriod)
                    .WithMany()
                    .HasForeignKey(e => e.FiscalPeriodId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.JournalEntryType)
                    .WithMany(t => t.JournalEntries)
                    .HasForeignKey(e => e.JournalEntryTypeId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.ReversalOfJournalEntry)
                    .WithMany()
                    .HasForeignKey(e => e.ReversalOfJournalEntryId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.JournalNumber).IsUnique();
                entity.HasIndex(e => e.FiscalPeriodId);
                entity.HasIndex(e => e.EntryDate);
                entity.HasIndex(e => e.Status);
            });

            // JournalEntryLines configuration
            modelBuilder.Entity<JournalEntryLine>(entity =>
            {
                entity.ToTable("JournalEntryLines");
                entity.HasKey(e => e.JournalEntryLineId);
                entity.Property(e => e.DebitAmount).HasColumnType("decimal(18,2)");
                entity.Property(e => e.CreditAmount).HasColumnType("decimal(18,2)");

                entity.HasOne(e => e.JournalEntry)
                    .WithMany(j => j.Lines)
                    .HasForeignKey(e => e.JournalEntryId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Account)
                    .WithMany()
                    .HasForeignKey(e => e.AccountId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Department)
                    .WithMany()
                    .HasForeignKey(e => e.DepartmentId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(e => new { e.JournalEntryId, e.LineNumber }).IsUnique();
                entity.HasIndex(e => e.AccountId);
            });
        }
    }
}
