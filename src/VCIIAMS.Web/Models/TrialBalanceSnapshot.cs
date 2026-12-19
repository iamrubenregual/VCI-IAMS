namespace VCIIAMS.Web.Models
{
    public class TrialBalanceSnapshot
    {
        public long Id { get; set; }
        public DateTime AsOfDate { get; set; }
        public int Version { get; set; }
        public int CreatedByUserId { get; set; }
        public string CreatedByUsername { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
        public List<TrialBalanceSnapshotAccount> Accounts { get; set; } = new();
        public TrialBalanceSnapshotApproval? Approval { get; set; }
    }

    public class TrialBalanceSnapshotAccount
    {
        public long Id { get; set; }
        public long SnapshotId { get; set; }
        public int AccountId { get; set; }
        public string AccountCode { get; set; } = string.Empty;
        public string AccountName { get; set; } = string.Empty;
        public decimal NetBalance { get; set; }
        public List<TrialBalanceSnapshotDetail> Details { get; set; } = new();
    }

    public class TrialBalanceSnapshotDetail
    {
        public long Id { get; set; }
        public long SnapshotAccountId { get; set; }
        public long JournalEntryLineId { get; set; }
        public int JournalEntryId { get; set; }
        public string JournalNumber { get; set; } = string.Empty;
        public DateTime EntryDate { get; set; }
        public string EntryStatus { get; set; } = string.Empty;
        public int LineNumber { get; set; }
        public string? DepartmentName { get; set; }
        public string? Description { get; set; }
        public string? ReferenceNumber { get; set; }
        public decimal DebitAmount { get; set; }
        public decimal CreditAmount { get; set; }
    }

    public class TrialBalanceSnapshotApproval
    {
        public long SnapshotId { get; set; }
        public int ApprovedByUserId { get; set; }
        public string ApprovedByUsername { get; set; } = string.Empty;
        public DateTime ApprovedAtUtc { get; set; }
    }

    public class TrialBalanceSnapshotSequence
    {
        public DateTime AsOfDate { get; set; }
        public int LastVersion { get; set; }
    }

    public class UserRole
    {
        public int UserRoleId { get; set; }
        public int UserId { get; set; }
        public int RoleId { get; set; }
    }

    public class Role
    {
        public int RoleId { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}
