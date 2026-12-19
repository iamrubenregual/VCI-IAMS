using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using VCIIAMS.Web.Data;
using VCIIAMS.Web.Models;
using VCIIAMS.Web.Security;

namespace VCIIAMS.Web.Controllers
{
    [Authorize(Policy = PermissionPolicies.UserCreate)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class UsersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IPasswordHasher<AuthenticationUser> _passwordHasher;
        private readonly ILogger<UsersController> _logger;

        public UsersController(ApplicationDbContext context, IPasswordHasher<AuthenticationUser> passwordHasher, ILogger<UsersController> logger)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new CreateUserViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateUserViewModel model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var username = model.Username.Trim();
            var email = model.Email.Trim();
            var firstName = model.FirstName.Trim();
            var lastName = model.LastName.Trim();
            if (firstName.Length == 0 || lastName.Length == 0)
            {
                ModelState.AddModelError(string.Empty, "First and last names are required.");
                return View(model);
            }

            if (await _context.Users.AsNoTracking()
                .AnyAsync(u => u.Username == username || u.Email == email, cancellationToken))
            {
                ModelState.AddModelError(string.Empty, "That username or email is already in use.");
                return View(model);
            }

            var creator = User.Identity?.Name
                ?? throw new InvalidOperationException("The authenticated user has no username claim.");
            var user = new AuthenticationUser
            {
                Username = username,
                Email = email,
                FirstName = firstName,
                LastName = lastName,
                CreatedBy = creator,
                IsActive = true,
                MustChangePassword = true
            };
            user.PasswordHash = _passwordHasher.HashPassword(user, model.TemporaryPassword);
            _context.Users.Add(user);
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.InnerException is MySqlException { Number: 1062 })
            {
                _logger.LogWarning("A user creation attempt conflicted with an existing username or email.");
                ModelState.AddModelError(string.Empty, "That username or email is already in use.");
                return View(model);
            }

            TempData["Success"] = $"User '{username}' was created without roles. Share the temporary password securely.";
            return RedirectToAction(nameof(Create));
        }
    }
}
