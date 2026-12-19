using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VCIIAMS.Web.Data;

namespace VCIIAMS.Web.Security
{
    public sealed class RequirePasswordChangeMiddleware
    {
        public const string TemporaryPasswordClaim = "temporary_password";
        private readonly RequestDelegate _next;

        public RequirePasswordChangeMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, ApplicationDbContext db)
        {
            var controller = context.Request.RouteValues["controller"]?.ToString();
            var action = context.Request.RouteValues["action"]?.ToString();
            var isPasswordOrLogout = string.Equals(controller, "Account", StringComparison.OrdinalIgnoreCase)
                && (string.Equals(action, "ChangePassword", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(action, "Logout", StringComparison.OrdinalIgnoreCase));

            if (!isPasswordOrLogout
                && context.User.Identity?.IsAuthenticated == true
                && int.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            {
                var mustChange = context.User.HasClaim(TemporaryPasswordClaim, "true")
                    || await db.Users.AsNoTracking()
                        .AnyAsync(u => u.UserId == userId && u.MustChangePassword, context.RequestAborted);
                if (mustChange)
                {
                    context.Response.Redirect(context.Request.PathBase + "/Account/ChangePassword");
                    return;
                }
            }

            await _next(context);
        }
    }
}
