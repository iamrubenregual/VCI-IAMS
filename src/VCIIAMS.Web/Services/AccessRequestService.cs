using Microsoft.EntityFrameworkCore;
using VCIIAMS.Web.Data;
using VCIIAMS.Web.Models;

namespace VCIIAMS.Web.Services
{
    public class AccessRequestService : IAccessRequestService
    {
        private readonly ApplicationDbContext _context;

        public AccessRequestService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<RoleAccessRequestListItemViewModel>> GetUserRequestsAsync(
            int userId,
            CancellationToken cancellationToken = default)
        {
            return await GetRequestsQuery()
                .Where(request => request.UserId == userId)
                .OrderByDescending(request => request.RequestedDate)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<RoleAccessRequestListItemViewModel>> GetPendingRequestsAsync(
            CancellationToken cancellationToken = default)
        {
            return await GetRequestsQuery()
                .Where(request => request.Status == RoleAccessRequestStatuses.Pending)
                .OrderBy(request => request.RequestedDate)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<AppRole>> GetAvailableRolesAsync(
            int userId,
            CancellationToken cancellationToken = default)
        {
            var assignedRoleIds = _context.UserRoles.AsNoTracking()
                .Where(userRole => userRole.UserId == userId)
                .Select(userRole => userRole.RoleId);
            var pendingRoleIds = _context.RoleAccessRequests.AsNoTracking()
                .Where(request => request.UserId == userId && request.Status == RoleAccessRequestStatuses.Pending)
                .Select(request => request.RoleId);

            return await _context.Roles.AsNoTracking()
                .Where(role => role.IsActive
                    && !assignedRoleIds.Contains(role.RoleId)
                    && !pendingRoleIds.Contains(role.RoleId))
                .OrderBy(role => role.RoleName)
                .ToListAsync(cancellationToken);
        }

        public async Task<AccessRequestOperationResult> CreateRequestAsync(
            int userId,
            int roleId,
            string reason,
            CancellationToken cancellationToken = default)
        {
            var normalizedReason = reason.Trim();
            if (normalizedReason.Length < 10 || normalizedReason.Length > 500)
            {
                return new AccessRequestOperationResult(false, "Explain the business need in 10 to 500 characters.");
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                cancellationToken);

            var roleIsActive = await _context.Roles.AsNoTracking()
                .AnyAsync(role => role.RoleId == roleId && role.IsActive, cancellationToken);
            if (!roleIsActive)
            {
                return new AccessRequestOperationResult(false, "That role is unavailable.");
            }

            var alreadyAssigned = await _context.UserRoles.AsNoTracking()
                .AnyAsync(userRole => userRole.UserId == userId && userRole.RoleId == roleId, cancellationToken);
            if (alreadyAssigned)
            {
                return new AccessRequestOperationResult(false, "You already have that role.");
            }

            var alreadyPending = await _context.RoleAccessRequests.AsNoTracking()
                .AnyAsync(request => request.UserId == userId
                    && request.RoleId == roleId
                    && request.Status == RoleAccessRequestStatuses.Pending, cancellationToken);
            if (alreadyPending)
            {
                return new AccessRequestOperationResult(false, "You already have a pending request for that role.");
            }

            _context.RoleAccessRequests.Add(new RoleAccessRequest
            {
                UserId = userId,
                RoleId = roleId,
                Reason = normalizedReason,
                Status = RoleAccessRequestStatuses.Pending,
                RequestedDate = DateTime.UtcNow
            });
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new AccessRequestOperationResult(true, "Your role request was submitted for administrator review.");
        }

        public async Task<AccessRequestOperationResult> ReviewRequestAsync(
            int reviewerId,
            string reviewerUsername,
            int requestId,
            bool approve,
            string? comment,
            CancellationToken cancellationToken = default)
        {
            var normalizedComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
            if (!approve && (normalizedComment == null || normalizedComment.Length < 10 || normalizedComment.Length > 500))
            {
                return new AccessRequestOperationResult(false, "Provide a rejection reason of 10 to 500 characters.");
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                cancellationToken);
            var request = await _context.RoleAccessRequests.AsNoTracking()
                .SingleOrDefaultAsync(
                    item => item.RoleAccessRequestId == requestId
                        && item.Status == RoleAccessRequestStatuses.Pending,
                    cancellationToken);

            if (request == null)
            {
                return new AccessRequestOperationResult(false, "The request is no longer pending.");
            }

            if (request.UserId == reviewerId)
            {
                return new AccessRequestOperationResult(false, "You cannot review your own role request.");
            }

            var requesterIsActive = await _context.Users.AsNoTracking()
                .AnyAsync(user => user.UserId == request.UserId && user.IsActive && !user.IsLocked, cancellationToken);
            var roleIsActive = await _context.Roles.AsNoTracking()
                .AnyAsync(role => role.RoleId == request.RoleId && role.IsActive, cancellationToken);
            if (approve && (!requesterIsActive || !roleIsActive))
            {
                return new AccessRequestOperationResult(false, "The requester or role is no longer active.");
            }

            var status = approve ? RoleAccessRequestStatuses.Approved : RoleAccessRequestStatuses.Rejected;
            var reviewedDate = DateTime.UtcNow;
            var claimed = await _context.RoleAccessRequests
                .Where(item => item.RoleAccessRequestId == requestId
                    && item.Status == RoleAccessRequestStatuses.Pending)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.Status, status)
                        .SetProperty(item => item.ReviewedByUserId, reviewerId)
                        .SetProperty(item => item.ReviewedDate, reviewedDate)
                        .SetProperty(item => item.ReviewComment, normalizedComment),
                    cancellationToken);

            if (claimed != 1)
            {
                return new AccessRequestOperationResult(false, "Another administrator has already reviewed this request.");
            }

            if (approve)
            {
                var existingAssignment = await _context.UserRoles
                    .AnyAsync(userRole => userRole.UserId == request.UserId && userRole.RoleId == request.RoleId, cancellationToken);

                if (!existingAssignment)
                {
                    _context.UserRoles.Add(new UserRole
                    {
                        UserId = request.UserId,
                        RoleId = request.RoleId,
                        AssignedBy = reviewerUsername,
                        AssignedDate = reviewedDate
                    });
                    _context.RoleAssignmentAudits.Add(new RoleAssignmentAudit
                    {
                        UserId = request.UserId,
                        RoleId = request.RoleId,
                        ChangedByUserId = reviewerId,
                        Action = "Granted",
                        Reason = request.Reason,
                        ChangedDate = reviewedDate
                    });
                    await _context.SaveChangesAsync(cancellationToken);
                }
            }

            await transaction.CommitAsync(cancellationToken);
            return new AccessRequestOperationResult(
                true,
                approve ? "Role request approved and access granted." : "Role request rejected.");
        }

        public async Task<IReadOnlyList<UserRoleAssignmentViewModel>> GetAssignmentsAsync(
            CancellationToken cancellationToken = default)
        {
            return await (
                from userRole in _context.UserRoles.AsNoTracking()
                join user in _context.Users.AsNoTracking() on userRole.UserId equals user.UserId
                join role in _context.Roles.AsNoTracking() on userRole.RoleId equals role.RoleId
                where role.IsActive
                orderby user.Username, role.RoleName
                select new UserRoleAssignmentViewModel
                {
                    UserRoleId = userRole.UserRoleId,
                    UserId = user.UserId,
                    Username = user.Username,
                    RoleName = role.RoleName,
                    AssignedDate = userRole.AssignedDate,
                    AssignedBy = userRole.AssignedBy
                }
            ).ToListAsync(cancellationToken);
        }

        public async Task<AccessRequestOperationResult> RevokeRoleAsync(
            int reviewerId,
            int userRoleId,
            string reason,
            CancellationToken cancellationToken = default)
        {
            var normalizedReason = reason.Trim();
            if (normalizedReason.Length < 10 || normalizedReason.Length > 500)
            {
                return new AccessRequestOperationResult(false, "Provide a revocation reason of 10 to 500 characters.");
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                cancellationToken);
            var assignment = await (
                from userRole in _context.UserRoles
                join role in _context.Roles on userRole.RoleId equals role.RoleId
                join user in _context.Users on userRole.UserId equals user.UserId
                where userRole.UserRoleId == userRoleId && role.IsActive
                select new
                {
                    UserRole = userRole,
                    RoleName = role.RoleName,
                    Username = user.Username,
                    UserIsActive = user.IsActive && !user.IsLocked
                }
            ).SingleOrDefaultAsync(cancellationToken);

            if (assignment == null)
            {
                return new AccessRequestOperationResult(false, "The role assignment was not found or is no longer active.");
            }

            if (assignment.UserRole.UserId == reviewerId)
            {
                return new AccessRequestOperationResult(false, "You cannot revoke your own role assignment.");
            }

            if (assignment.RoleName == "Super Admin" && assignment.UserIsActive)
            {
                var superAdminRoleId = assignment.UserRole.RoleId;
                var otherSuperAdmins = await (
                    from userRole in _context.UserRoles
                    join user in _context.Users on userRole.UserId equals user.UserId
                    where userRole.RoleId == superAdminRoleId
                        && userRole.UserId != assignment.UserRole.UserId
                        && user.IsActive
                        && !user.IsLocked
                    select userRole.UserRoleId
                ).CountAsync(cancellationToken);
                if (otherSuperAdmins == 0)
                {
                    return new AccessRequestOperationResult(false, "The last Super Admin role cannot be revoked.");
                }
            }

            var changedDate = DateTime.UtcNow;
            _context.UserRoles.Remove(assignment.UserRole);
            _context.RoleAssignmentAudits.Add(new RoleAssignmentAudit
            {
                UserId = assignment.UserRole.UserId,
                RoleId = assignment.UserRole.RoleId,
                ChangedByUserId = reviewerId,
                Action = "Revoked",
                Reason = normalizedReason,
                ChangedDate = changedDate
            });
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new AccessRequestOperationResult(
                true,
                $"Role '{assignment.RoleName}' was revoked from {assignment.Username}.");
        }

        private IQueryable<RoleAccessRequestListItemViewModel> GetRequestsQuery()
        {
            return
                from request in _context.RoleAccessRequests.AsNoTracking()
                join user in _context.Users.AsNoTracking() on request.UserId equals user.UserId
                join role in _context.Roles.AsNoTracking() on request.RoleId equals role.RoleId
                join reviewer in _context.Users.AsNoTracking()
                    on request.ReviewedByUserId equals (int?)reviewer.UserId into reviewers
                from reviewer in reviewers.DefaultIfEmpty()
                select new RoleAccessRequestListItemViewModel
                {
                    RoleAccessRequestId = request.RoleAccessRequestId,
                    UserId = request.UserId,
                    Requester = user.Username,
                    RoleName = role.RoleName,
                    Reason = request.Reason,
                    Status = request.Status,
                    RequestedDate = request.RequestedDate,
                    Reviewer = reviewer == null ? null : reviewer.Username,
                    ReviewedDate = request.ReviewedDate,
                    ReviewComment = request.ReviewComment
                };
        }
    }
}
