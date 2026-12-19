using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VCIIAMS.Web.Models;
using VCIIAMS.Web.Security;
using VCIIAMS.Web.Services;

namespace VCIIAMS.Web.Controllers
{
    public class AccessRequestsController : Controller
    {
        private readonly IAccessRequestService _accessRequestService;

        public AccessRequestsController(IAccessRequestService accessRequestService)
        {
            _accessRequestService = accessRequestService;
        }

        [HttpGet]
        [Authorize(Policy = PermissionPolicies.ActiveUser)]
        public async Task<IActionResult> MyRequests(CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            var requests = await _accessRequestService.GetUserRequestsAsync(userId, cancellationToken);
            var roles = await _accessRequestService.GetAvailableRolesAsync(userId, cancellationToken);

            ViewBag.AvailableRoles = new SelectList(roles, "RoleId", "RoleName");
            return View(requests);
        }

        [HttpPost]
        [Authorize(Policy = PermissionPolicies.ActiveUser)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RoleAccessRequestCreateViewModel model, CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            if (!ModelState.IsValid)
            {
                var requests = await _accessRequestService.GetUserRequestsAsync(userId, cancellationToken);
                var roles = await _accessRequestService.GetAvailableRolesAsync(userId, cancellationToken);
                ViewBag.AvailableRoles = new SelectList(roles, "RoleId", "RoleName", model.RoleId);
                return View(nameof(MyRequests), requests);
            }

            var result = await _accessRequestService.CreateRequestAsync(userId, model.RoleId, model.Reason, cancellationToken);
            TempData[result.Succeeded ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(MyRequests));
        }

        [HttpGet]
        [Authorize(Policy = PermissionPolicies.AccessRequestsReview)]
        public async Task<IActionResult> Review(CancellationToken cancellationToken)
        {
            var requests = await _accessRequestService.GetPendingRequestsAsync(cancellationToken);
            return View(requests);
        }

        [HttpPost]
        [Authorize(Policy = PermissionPolicies.AccessRequestsReview)]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Approve(RoleAccessRequestReviewViewModel model, CancellationToken cancellationToken)
        {
            return ReviewRequestAsync(model, approve: true, cancellationToken);
        }

        [HttpPost]
        [Authorize(Policy = PermissionPolicies.AccessRequestsReview)]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Reject(RoleAccessRequestReviewViewModel model, CancellationToken cancellationToken)
        {
            return ReviewRequestAsync(model, approve: false, cancellationToken);
        }

        [HttpGet]
        [Authorize(Policy = PermissionPolicies.RoleAssignmentsManage)]
        public async Task<IActionResult> Assignments(CancellationToken cancellationToken)
        {
            var assignments = await _accessRequestService.GetAssignmentsAsync(cancellationToken);
            return View(assignments);
        }

        [HttpPost]
        [Authorize(Policy = PermissionPolicies.RoleAssignmentsManage)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Revoke(RoleAssignmentRevokeViewModel model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Provide a reason of 10 to 500 characters to revoke a role.";
                return RedirectToAction(nameof(Assignments));
            }

            var result = await _accessRequestService.RevokeRoleAsync(
                GetCurrentUserId(),
                model.UserRoleId,
                model.Reason,
                cancellationToken);
            TempData[result.Succeeded ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Assignments));
        }

        private async Task<IActionResult> ReviewRequestAsync(
            RoleAccessRequestReviewViewModel model,
            bool approve,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid || (!approve && string.IsNullOrWhiteSpace(model.ReviewComment)))
            {
                TempData["Error"] = approve
                    ? "The review request was invalid."
                    : "Provide a rejection reason of 10 to 500 characters.";
                return RedirectToAction(nameof(Review));
            }

            var reviewerId = GetCurrentUserId();
            var reviewerUsername = User.Identity?.Name
                ?? throw new InvalidOperationException("The authenticated user has no username claim.");
            var result = await _accessRequestService.ReviewRequestAsync(
                reviewerId,
                reviewerUsername,
                model.RoleAccessRequestId,
                approve,
                model.ReviewComment,
                cancellationToken);

            TempData[result.Succeeded ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Review));
        }

        private int GetCurrentUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(value, out var userId)
                ? userId
                : throw new InvalidOperationException("The authenticated user has no valid user ID claim.");
        }
    }
}
