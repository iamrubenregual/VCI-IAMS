using Microsoft.AspNetCore.Authorization;
using VCIIAMS.Web.Services;

namespace VCIIAMS.Web.Security
{
    public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
    {
        private readonly IAccessControlService _accessControlService;

        public PermissionAuthorizationHandler(IAccessControlService accessControlService)
        {
            _accessControlService = accessControlService;
        }

        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            PermissionRequirement requirement)
        {
            if (await _accessControlService.HasPermissionAsync(context.User, requirement.PermissionCode))
            {
                context.Succeed(requirement);
            }
        }
    }
}
