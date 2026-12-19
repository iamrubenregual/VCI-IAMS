using VCIIAMS.Web.Models;

namespace VCIIAMS.Web.Services
{
    public interface IAccessRequestService
    {
        Task<IReadOnlyList<RoleAccessRequestListItemViewModel>> GetUserRequestsAsync(int userId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<RoleAccessRequestListItemViewModel>> GetPendingRequestsAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<AppRole>> GetAvailableRolesAsync(int userId, CancellationToken cancellationToken = default);
        Task<AccessRequestOperationResult> CreateRequestAsync(int userId, int roleId, string reason, CancellationToken cancellationToken = default);
        Task<AccessRequestOperationResult> ReviewRequestAsync(int reviewerId, string reviewerUsername, int requestId, bool approve, string? comment, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<UserRoleAssignmentViewModel>> GetAssignmentsAsync(CancellationToken cancellationToken = default);
        Task<AccessRequestOperationResult> RevokeRoleAsync(int reviewerId, int userRoleId, string reason, CancellationToken cancellationToken = default);
    }

    public sealed record AccessRequestOperationResult(bool Succeeded, string Message);
}
