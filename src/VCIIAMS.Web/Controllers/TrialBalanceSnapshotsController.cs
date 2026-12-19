using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using VCIIAMS.Web.Security;
using VCIIAMS.Web.Services;

namespace VCIIAMS.Web.Controllers
{
    [Authorize(Policy = PermissionPolicies.TrialBalanceView)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class TrialBalanceSnapshotsController : Controller
    {
        private readonly TrialBalanceSnapshotService _snapshots;

        public TrialBalanceSnapshotsController(TrialBalanceSnapshotService snapshots)
        {
            _snapshots = snapshots;
        }

        private async Task<SnapshotAccess?> GetAccessAsync()
        {
            return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
                ? await _snapshots.GetAccessAsync(userId)
                : null;
        }

        public async Task<IActionResult> Index()
        {
            if (await GetAccessAsync() == null)
                return StatusCode(StatusCodes.Status403Forbidden, "Your account cannot access snapshots.");
            return View(await _snapshots.GetHistoryAsync());
        }

        public async Task<IActionResult> Details(long id)
        {
            var access = await GetAccessAsync();
            if (access == null)
                return StatusCode(StatusCodes.Status403Forbidden, "Your account cannot access snapshots.");
            var snapshot = await _snapshots.GetAsync(id);
            if (snapshot == null)
                return NotFound();
            ViewBag.CanApprove = access.CanApprove && access.UserId != snapshot.CreatedByUserId;
            return View(snapshot);
        }

        public async Task<IActionResult> Account(long snapshotId, long id)
        {
            if (await GetAccessAsync() == null)
                return StatusCode(StatusCodes.Status403Forbidden, "Your account cannot access snapshots.");
            var snapshot = await _snapshots.GetAsync(snapshotId);
            var account = await _snapshots.GetAccountAsync(snapshotId, id);
            if (snapshot == null || account == null)
                return NotFound();
            ViewBag.Snapshot = snapshot;
            return View(account);
        }

        [HttpPost]
        [Authorize(Policy = PermissionPolicies.TrialBalanceSnapshotCreate)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DateTime? asOf)
        {
            var access = await GetAccessAsync();
            if (access == null || !access.CanSave)
                return StatusCode(StatusCodes.Status403Forbidden, "Your account is not permitted to save snapshots.");
            if (!ModelState.IsValid || !asOf.HasValue)
                return BadRequest("Enter a valid as-of date.");
            var snapshot = await _snapshots.CreateAsync(asOf.Value, access);
            if (snapshot == null)
            {
                TempData["Warning"] = "No posted activity exists for the selected date; no snapshot was saved.";
                return RedirectToAction("TrialBalance", "JournalEntries", new { asOf = asOf.Value.ToString("yyyy-MM-dd") });
            }
            TempData["Success"] = "Trial balance snapshot saved for review.";
            return RedirectToAction(nameof(Details), new { id = snapshot.Id });
        }

        [HttpPost]
        [Authorize(Policy = PermissionPolicies.TrialBalanceSnapshotApprove)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(long id)
        {
            var access = await GetAccessAsync();
            if (access == null || !access.CanApprove)
                return StatusCode(StatusCodes.Status403Forbidden, "Your account is not permitted to approve snapshots.");
            try
            {
                var error = await _snapshots.ApproveAsync(id, access);
                if (error != null)
                    TempData["Error"] = error;
                else
                    TempData["Success"] = "Trial balance snapshot approved.";
            }
            catch (DbUpdateException ex) when (ex.GetBaseException() is MySqlException mysql && mysql.Number == 1062)
            {
                TempData["Warning"] = "This snapshot has already been approved.";
            }
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
