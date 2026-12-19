using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VCIIAMS.Web.Models;
using VCIIAMS.Web.Security;
using VCIIAMS.Web.Services;
using VCIIAMS.Web.Helpers;

namespace VCIIAMS.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly IChartOfAccountService _accountService;
        private readonly IFiscalPeriodService _fiscalPeriodService;
        private readonly ILogger<HomeController> _logger;
        private readonly IAppLogService _logService;
        private readonly IAccessControlService _accessControlService;

        public HomeController(
            IChartOfAccountService accountService,
            IFiscalPeriodService fiscalPeriodService,
            ILogger<HomeController> logger,
            IAppLogService logService,
            IAccessControlService accessControlService)
        {
            _accountService = accountService;
            _fiscalPeriodService = fiscalPeriodService;
            _logger = logger;
            _logService = logService;
            _accessControlService = accessControlService;
        }

        [Authorize(Policy = PermissionPolicies.DashboardView)]
        public async Task<IActionResult> Index()
        {
            try
            {
                var permissions = await _accessControlService.GetPermissionsAsync(User);
                ViewBag.CanViewAccounts = permissions.Contains(PermissionCodes.ChartOfAccountsView);
                ViewBag.CanViewFiscalPeriods = permissions.Contains(PermissionCodes.FiscalPeriodsView);
                ViewBag.CanCreateAccounts = permissions.Contains(PermissionCodes.ChartOfAccountsCreate);
                ViewBag.CanCreateFiscalYears = permissions.Contains(PermissionCodes.FiscalYearCreate);
                ViewBag.CanCreateJournalEntries = permissions.Contains(PermissionCodes.JournalEntriesCreate);

                if (ViewBag.CanViewAccounts)
                {
                    var allAccounts = await _accountService.GetAllAccountsAsync(includeInactive: false);
                    ViewBag.TotalAccounts = allAccounts.Count();
                    ViewBag.HeaderAccounts = allAccounts.Count(account => account.IsHeader);
                    ViewBag.DetailAccounts = allAccounts.Count(account => !account.IsHeader);
                    ViewBag.AccountsByType = allAccounts
                        .GroupBy(account => new { account.AccountTypeId, account.TypeName })
                        .Select(group => new { TypeName = group.Key.TypeName, Count = group.Count() })
                        .ToList();
                }

                if (ViewBag.CanViewFiscalPeriods)
                {
                    var allFiscalYears = await _fiscalPeriodService.GetAllFiscalYearsAsync(includeInactive: false);
                    ViewBag.TotalFiscalYears = allFiscalYears.Count();
                    ViewBag.OpenFiscalYears = allFiscalYears.Count(year => !year.IsClosed);
                    ViewBag.CurrentPeriod = await _fiscalPeriodService.GetCurrentFiscalPeriodAsync();
                }

                _logService.LogAppEvent(new AppLog("Dashboard loaded", "Index"));

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading dashboard");
                TempData["Error"] = "Error loading dashboard: " + ex.Message;
                return View();
            }
        }

        [AllowAnonymous]
        public IActionResult Error()
        {
            return View();
        }
    }
}
