using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VCIIAMS.Web.Data;
using VCIIAMS.Web.Security;

namespace VCIIAMS.Web.Services
{
    public class AccessControlService : IAccessControlService
    {
        private readonly ApplicationDbContext _context;
        private int? _loadedUserId;
        private UserAccessSnapshot? _snapshot;

        public AccessControlService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<bool> IsActiveUserAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default)
        {
            var snapshot = await GetSnapshotAsync(principal, cancellationToken);
            return snapshot.IsActive;
        }

        public async Task<bool> HasPermissionAsync(
            ClaimsPrincipal principal,
            string permissionCode,
            CancellationToken cancellationToken = default)
        {
            var snapshot = await GetSnapshotAsync(principal, cancellationToken);
            return snapshot.IsActive && snapshot.Permissions.Contains(permissionCode);
        }

        public async Task<IReadOnlySet<string>> GetPermissionsAsync(
            ClaimsPrincipal principal,
            CancellationToken cancellationToken = default)
        {
            var snapshot = await GetSnapshotAsync(principal, cancellationToken);
            return snapshot.IsActive ? snapshot.Permissions : new HashSet<string>();
        }

        private async Task<UserAccessSnapshot> GetSnapshotAsync(
            ClaimsPrincipal principal,
            CancellationToken cancellationToken)
        {
            if (!int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            {
                return UserAccessSnapshot.Inactive;
            }

            if (_loadedUserId == userId && _snapshot != null)
            {
                return _snapshot;
            }

            _loadedUserId = userId;
            var isActive = await _context.Users.AsNoTracking()
                .AnyAsync(user => user.UserId == userId && user.IsActive && !user.IsLocked, cancellationToken);

            if (!isActive)
            {
                _snapshot = UserAccessSnapshot.Inactive;
                return _snapshot;
            }

            var permissions = await (
                from userRole in _context.UserRoles.AsNoTracking()
                join role in _context.Roles.AsNoTracking() on userRole.RoleId equals role.RoleId
                join rolePermission in _context.RolePermissions.AsNoTracking() on role.RoleId equals rolePermission.RoleId
                join permission in _context.Permissions.AsNoTracking() on rolePermission.PermissionId equals permission.PermissionId
                where userRole.UserId == userId && role.IsActive && permission.IsActive
                select permission.PermissionCode
            ).Distinct().ToListAsync(cancellationToken);

            _snapshot = new UserAccessSnapshot(true, new HashSet<string>(permissions, StringComparer.Ordinal));
            return _snapshot;
        }

        private sealed record UserAccessSnapshot(bool IsActive, IReadOnlySet<string> Permissions)
        {
            public static UserAccessSnapshot Inactive { get; } =
                new(false, new HashSet<string>(StringComparer.Ordinal));
        }
    }
}
