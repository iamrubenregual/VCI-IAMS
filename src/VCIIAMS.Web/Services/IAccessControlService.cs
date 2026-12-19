using System.Security.Claims;

namespace VCIIAMS.Web.Services
{
    public interface IAccessControlService
    {
        Task<bool> IsActiveUserAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default);
        Task<bool> HasPermissionAsync(ClaimsPrincipal principal, string permissionCode, CancellationToken cancellationToken = default);
        Task<IReadOnlySet<string>> GetPermissionsAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default);
    }
}
