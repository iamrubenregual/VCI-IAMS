using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VCIIAMS.Web.Data;
using VCIIAMS.Web.Models;
using VCIIAMS.Web.Security;
using VCIIAMS.Web.Services;

namespace VCIIAMS.Web.Controllers
{
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IPasswordHasher<AuthenticationUser> _passwordHasher;
        private readonly IAccessControlService _accessControlService;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
            ApplicationDbContext context,
            IPasswordHasher<AuthenticationUser> passwordHasher,
            IAccessControlService accessControlService,
            ILogger<AccountController> logger)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _accessControlService = accessControlService;
            _logger = logger;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return await _accessControlService.HasPermissionAsync(User, PermissionCodes.DashboardView)
                    ? RedirectToAction("Index", "Home")
                    : RedirectToAction(nameof(AccessRequestsController.MyRequests), "AccessRequests");
            }

            ViewBag.ReturnUrl = returnUrl;
            return View(new LoginViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.ReturnUrl = returnUrl;
                return View(model);
            }

            var username = model.Username.Trim();
            var user = await _context.Users.AsNoTracking()
                .SingleOrDefaultAsync(u => u.Username == username);

            var passwordResult = PasswordVerificationResult.Failed;
            if (user != null && user.IsActive && !user.IsLocked)
            {
                try
                {
                    passwordResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.Password);
                }
                catch (FormatException)
                {
                    _logger.LogWarning("User {UserId} has an invalid password hash", user.UserId);
                }
            }

            if (user == null || passwordResult == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(string.Empty, "Invalid username or password, or the account is unavailable.");
                ViewBag.ReturnUrl = returnUrl;
                return View(model);
            }

            if (passwordResult == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _passwordHasher.HashPassword(user, model.Password);
                _context.Users.Update(user);
                await _context.SaveChangesAsync();
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.Username)
            };
            if (user.MustChangePassword)
            {
                claims.Add(new Claim(RequirePasswordChangeMiddleware.TemporaryPasswordClaim, "true"));
            }
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            if (user.MustChangePassword)
            {
                return RedirectToAction(nameof(ChangePassword));
            }

            var principal = new ClaimsPrincipal(identity);
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return await _accessControlService.HasPermissionAsync(principal, PermissionCodes.DashboardView)
                ? RedirectToAction("Index", "Home")
                : RedirectToAction(nameof(AccessRequestsController.MyRequests), "AccessRequests");
        }

        [HttpGet]
        [Authorize(Policy = PermissionPolicies.ActiveUser)]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        [HttpPost]
        [Authorize(Policy = PermissionPolicies.ActiveUser)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            {
                throw new InvalidOperationException("The authenticated user has no valid user ID claim.");
            }

            var user = await _context.Users.AsNoTracking()
                .SingleAsync(u => u.UserId == userId && u.IsActive && !u.IsLocked, cancellationToken);
            if (!user.MustChangePassword && !User.HasClaim(RequirePasswordChangeMiddleware.TemporaryPasswordClaim, "true"))
            {
                return Forbid();
            }

            PasswordVerificationResult result;
            try
            {
                result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.CurrentPassword);
            }
            catch (FormatException)
            {
                _logger.LogWarning("User {UserId} has an invalid password hash", user.UserId);
                result = PasswordVerificationResult.Failed;
            }

            if (result == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(nameof(model.CurrentPassword), "The current password is incorrect.");
                return View(model);
            }

            if (model.CurrentPassword == model.NewPassword)
            {
                ModelState.AddModelError(nameof(model.NewPassword), "Choose a different password.");
                return View(model);
            }

            var newHash = _passwordHasher.HashPassword(user, model.NewPassword);
            var updated = await _context.Users
                .Where(u => u.UserId == userId && u.IsActive && !u.IsLocked && u.PasswordHash == user.PasswordHash)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(u => u.PasswordHash, newHash)
                    .SetProperty(u => u.MustChangePassword, false), cancellationToken);
            if (updated != 1)
            {
                ModelState.AddModelError(string.Empty, "The account changed. Sign in again and retry.");
                return View(model);
            }

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["PasswordChanged"] = "Password changed. Sign in with your new password.";
            return RedirectToAction(nameof(Login));
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
