using Microsoft.AspNetCore.Authorization;
using VCIIAMS.Web.Services;

namespace VCIIAMS.Web.Security
{
    public sealed class ActiveUserAuthorizationHandler : AuthorizationHandler<ActiveUserRequirement>
    {
        private readonly IAccessControlService _accessControlService;

        public ActiveUserAuthorizationHandler(IAccessControlService accessControlService)
        {
            _accessControlService = accessControlService;
        }

        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            ActiveUserRequirement requirement)
        {
            if (await _accessControlService.IsActiveUserAsync(context.User))
            {
                context.Succeed(requirement);
            }
        }
    }
}
