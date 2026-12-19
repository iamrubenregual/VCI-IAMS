using System.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VCIIAMS.Web.Data;
using VCIIAMS.Web.Models;
using VCIIAMS.Web.Security;

namespace VCIIAMS.Web.Services
{
    public class TrialBalanceSnapshotService
    {
        private readonly ApplicationDbContext _context;
        private readonly IAccessControlService _accessControl;

        public TrialBalanceSnapshotService(ApplicationDbContext context, IAccessControlService accessControl)
        {
            _context = context;
            _accessControl = accessControl;
        }

        public async Task<SnapshotAccess?> GetAccessAsync(int userId)
        {
            var user = await _context.Users.AsNoTracking()
                .SingleOrDefaultAsync(u => u.UserId == userId && u.IsActive && !u.IsLocked);
            if (user == null)
                return null;

            var principal = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, userId.ToString()) }, "SnapshotAccess"));
            var permissions = await _accessControl.GetPermissionsAsync(principal);
            if (!permissions.Contains(PermissionCodes.TrialBalanceView))
                return null;

            return new SnapshotAccess(
                user.UserId,
                user.Username,
                permissions.Contains(PermissionCodes.TrialBalanceSnapshotCreate),
                permissions.Contains(PermissionCodes.TrialBalanceSnapshotApprove));
        }

        public async Task<TrialBalanceSnapshot?> CreateAsync(DateTime asOf, SnapshotAccess user)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);
            var date = asOf.Date;
            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO `TrialBalanceSnapshotSequences` (`AsOfDate`, `LastVersion`) VALUES ({date}, 1) ON DUPLICATE KEY UPDATE `LastVersion` = `LastVersion` + 1");
            var version = await _context.TrialBalanceSnapshotSequences.AsNoTracking()
                .Where(s => s.AsOfDate == date).Select(s => s.LastVersion).SingleAsync();

            var source = await _context.JournalEntryLines.AsNoTracking()
                .Where(line => (line.JournalEntry!.Status == "POSTED" || line.JournalEntry.Status == "REVERSED")
                    && line.JournalEntry.EntryDate <= date)
                .Select(line => new
                {
                    line.AccountId,
                    line.Account!.AccountCode,
                    line.Account.AccountName,
                    line.JournalEntryLineId,
                    line.JournalEntryId,
                    line.JournalEntry!.JournalNumber,
                    line.JournalEntry.EntryDate,
                    line.JournalEntry.Status,
                    line.LineNumber,
                    DepartmentName = line.Department == null ? null : line.Department.DepartmentName,
                    Description = line.Description ?? line.JournalEntry.Description,
                    line.ReferenceNumber,
                    line.DebitAmount,
                    line.CreditAmount
                }).ToListAsync();

            if (source.Count == 0)
                return null;

            var snapshot = new TrialBalanceSnapshot
            {
                AsOfDate = date,
                Version = version,
                CreatedByUserId = user.UserId,
                CreatedByUsername = user.Username,
                CreatedAtUtc = DateTime.UtcNow,
                Accounts = source.GroupBy(line => new { line.AccountId, line.AccountCode, line.AccountName })
                    .OrderBy(group => group.Key.AccountCode)
                    .Select(group => new TrialBalanceSnapshotAccount
                    {
                        AccountId = group.Key.AccountId,
                        AccountCode = group.Key.AccountCode,
                        AccountName = group.Key.AccountName,
                        NetBalance = group.Sum(line => line.DebitAmount - line.CreditAmount),
                        Details = group.Select(line => new TrialBalanceSnapshotDetail
                        {
                            JournalEntryLineId = line.JournalEntryLineId,
                            JournalEntryId = line.JournalEntryId,
                            JournalNumber = line.JournalNumber,
                            EntryDate = line.EntryDate,
                            EntryStatus = line.Status,
                            LineNumber = line.LineNumber,
                            DepartmentName = line.DepartmentName,
                            Description = line.Description,
                            ReferenceNumber = line.ReferenceNumber,
                            DebitAmount = line.DebitAmount,
                            CreditAmount = line.CreditAmount
                        }).ToList()
                    }).ToList()
            };
            _context.TrialBalanceSnapshots.Add(snapshot);
            await _context.SaveChangesAsync();
            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO `TrialBalanceSnapshotSeals` (`SnapshotId`) VALUES ({snapshot.Id})");
            await transaction.CommitAsync();
            return snapshot;
        }

        public async Task<IReadOnlyList<TrialBalanceSnapshot>> GetHistoryAsync()
        {
            return await _context.TrialBalanceSnapshots.AsNoTracking()
                .Include(s => s.Approval)
                .OrderByDescending(s => s.AsOfDate).ThenByDescending(s => s.Version)
                .ToListAsync();
        }

        public async Task<TrialBalanceSnapshot?> GetAsync(long id)
        {
            return await _context.TrialBalanceSnapshots.AsNoTracking()
                .Include(s => s.Accounts)
                .Include(s => s.Approval)
                .AsSplitQuery()
                .SingleOrDefaultAsync(s => s.Id == id);
        }

        public async Task<TrialBalanceSnapshotAccount?> GetAccountAsync(long snapshotId, long accountId)
        {
            return await _context.TrialBalanceSnapshotAccounts.AsNoTracking()
                .Include(a => a.Details)
                .SingleOrDefaultAsync(a => a.SnapshotId == snapshotId && a.Id == accountId);
        }

        public async Task<string?> ApproveAsync(long id, SnapshotAccess user)
        {
            var snapshot = await GetAsync(id);
            if (snapshot == null)
                return "Snapshot not found.";
            if (snapshot.Approval != null)
                return "This snapshot has already been approved.";
            if (snapshot.CreatedByUserId == user.UserId)
                return "A different authorized user must approve this snapshot.";
            if (snapshot.Accounts.Count == 0 || snapshot.Accounts.Sum(a => a.NetBalance) != 0)
                return "Only a non-empty, balanced snapshot can be approved.";

            _context.TrialBalanceSnapshotApprovals.Add(new TrialBalanceSnapshotApproval
            {
                SnapshotId = id,
                ApprovedByUserId = user.UserId,
                ApprovedByUsername = user.Username,
                ApprovedAtUtc = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();
            return null;
        }
    }

    public record SnapshotAccess(int UserId, string Username, bool CanSave, bool CanApprove);
}
