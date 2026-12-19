namespace VCIIAMS.Web.Security
{
    public static class PermissionPolicies
    {
        public const string ActiveUser = "ActiveUser";
        public const string DashboardView = PermissionCodes.DashboardView;
        public const string ChartOfAccountsView = PermissionCodes.ChartOfAccountsView;
        public const string ChartOfAccountsCreate = PermissionCodes.ChartOfAccountsCreate;
        public const string ChartOfAccountsEdit = PermissionCodes.ChartOfAccountsEdit;
        public const string ChartOfAccountsDelete = PermissionCodes.ChartOfAccountsDelete;
        public const string FiscalPeriodsView = PermissionCodes.FiscalPeriodsView;
        public const string FiscalYearCreate = PermissionCodes.FiscalYearCreate;
        public const string FiscalYearEdit = PermissionCodes.FiscalYearEdit;
        public const string FiscalYearClose = PermissionCodes.FiscalYearClose;
        public const string FiscalPeriodClose = PermissionCodes.FiscalPeriodClose;
        public const string JournalEntriesView = PermissionCodes.JournalEntriesView;
        public const string JournalEntriesCreate = PermissionCodes.JournalEntriesCreate;
        public const string JournalEntriesEdit = PermissionCodes.JournalEntriesEdit;
        public const string JournalEntriesPost = PermissionCodes.JournalEntriesPost;
        public const string JournalEntriesReverse = PermissionCodes.JournalEntriesReverse;
        public const string JournalEntriesVoid = PermissionCodes.JournalEntriesVoid;
        public const string JournalEntriesDelete = PermissionCodes.JournalEntriesDelete;
        public const string GeneralLedgerView = PermissionCodes.GeneralLedgerView;
        public const string TrialBalanceView = PermissionCodes.TrialBalanceView;
        public const string TrialBalanceSnapshotCreate = PermissionCodes.TrialBalanceSnapshotCreate;
        public const string TrialBalanceSnapshotApprove = PermissionCodes.TrialBalanceSnapshotApprove;
        public const string AccessRequestsReview = PermissionCodes.AccessRequestsReview;
        public const string RoleAssignmentsManage = PermissionCodes.RoleAssignmentsManage;
        public const string UserCreate = PermissionCodes.UserCreate;
    }
}
