namespace VCIIAMS.Web.Security
{
    public static class PermissionCodes
    {
        public const string DenyByDefault = "__DENY_BY_DEFAULT__";
        public const string DashboardView = "DASHBOARD_VIEW";
        public const string ChartOfAccountsView = "COA_VIEW";
        public const string ChartOfAccountsCreate = "COA_CREATE";
        public const string ChartOfAccountsEdit = "COA_EDIT";
        public const string ChartOfAccountsDelete = "COA_DELETE";
        public const string FiscalPeriodsView = "FISCAL_PERIOD_VIEW";
        public const string FiscalYearCreate = "FISCAL_YEAR_CREATE";
        public const string FiscalYearEdit = "FISCAL_YEAR_EDIT";
        public const string FiscalYearClose = "FISCAL_YEAR_CLOSE";
        public const string FiscalPeriodClose = "FISCAL_PERIOD_CLOSE";
        public const string JournalEntriesView = "JE_VIEW";
        public const string JournalEntriesCreate = "JE_CREATE";
        public const string JournalEntriesEdit = "JE_EDIT";
        public const string JournalEntriesPost = "JE_POST";
        public const string JournalEntriesReverse = "JE_REVERSE";
        public const string JournalEntriesVoid = "JE_VOID";
        public const string JournalEntriesDelete = "JE_DELETE";
        public const string GeneralLedgerView = "GL_VIEW";
        public const string TrialBalanceView = "TB_VIEW";
        public const string TrialBalanceSnapshotCreate = "TB_SNAPSHOT_CREATE";
        public const string TrialBalanceSnapshotApprove = "TB_SNAPSHOT_APPROVE";
        public const string AccessRequestsReview = "ACCESS_REQUEST_REVIEW";
        public const string RoleAssignmentsManage = "ROLE_ASSIGNMENT_MANAGE";
        public const string UserCreate = "USER_CREATE";

        public static IReadOnlyList<string> All { get; } = new[]
        {
            DashboardView,
            ChartOfAccountsView,
            ChartOfAccountsCreate,
            ChartOfAccountsEdit,
            ChartOfAccountsDelete,
            FiscalPeriodsView,
            FiscalYearCreate,
            FiscalYearEdit,
            FiscalYearClose,
            FiscalPeriodClose,
            JournalEntriesView,
            JournalEntriesCreate,
            JournalEntriesEdit,
            JournalEntriesPost,
            JournalEntriesReverse,
            JournalEntriesVoid,
            JournalEntriesDelete,
            GeneralLedgerView,
            TrialBalanceView,
            TrialBalanceSnapshotCreate,
            TrialBalanceSnapshotApprove,
            AccessRequestsReview,
            RoleAssignmentsManage,
            UserCreate
        };
    }
}
