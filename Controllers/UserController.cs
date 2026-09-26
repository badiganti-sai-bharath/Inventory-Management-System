using System.Security.Claims;
using InventoryManagementSystem.Authorization;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Data.Services;
using InventoryManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Controllers
{
    public class UsersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly PasswordService _passwordService;

        public UsersController(
            ApplicationDbContext context,
            PasswordService passwordService)
        {
            _context = context;
            _passwordService = passwordService;
        }


        // =========================================================
        // INDEX
        // Permission: User.View
        // =========================================================

        [PermissionAuthorize("User.View")]
        public async Task<IActionResult> Index(
            string? search,
            int? roleId,
            string? status)
        {
            var query = _context.Users
                .Include(u => u.Role)
                .AsQueryable();

            // Search
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(u =>
                    u.FirstName.Contains(search) ||
                    u.LastName.Contains(search) ||
                    u.Email.Contains(search) ||
                    u.Username.Contains(search) ||
                    u.EmployeeId.Contains(search) ||
                    (u.Department != null &&
                     u.Department.Contains(search)));
            }


            // Role filter
            if (roleId.HasValue)
            {
                query = query.Where(
                    u => u.RoleId == roleId.Value);
            }


            // Status filter
            if (string.Equals(
                    status,
                    "Active",
                    StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(u => u.IsActive);
            }
            else if (string.Equals(
                         status,
                         "Inactive",
                         StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(u => !u.IsActive);
            }


            var users = await query
                .OrderBy(u => u.FirstName)
                .ThenBy(u => u.LastName)
                .ToListAsync();


            ViewBag.Search = search;
            ViewBag.RoleId = roleId;
            ViewBag.Status = status;

            await LoadRoles();

            return View(users);
        }


        // =========================================================
        // DETAILS
        // Permission: User.View
        // =========================================================

        [PermissionAuthorize("User.View")]
        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }


            var user = await _context.Users
                .Include(u => u.Role)

                .Include(u => u.AssetAssignments)
                    .ThenInclude(a => a.Asset)
                        .ThenInclude(a => a!.Category)

                .Include(u => u.AssetAssignments)
                    .ThenInclude(a => a.Asset)
                        .ThenInclude(a => a!.Organisation)

                .Include(u => u.AssetAssignments)
                    .ThenInclude(a => a.Asset)
                        .ThenInclude(a => a!.Department)

                .FirstOrDefaultAsync(
                    u => u.Id == id);


            if (user == null)
            {
                return NotFound();
            }


            return View(user);
        }


        // =========================================================
        // CREATE - GET
        // Permission: User.Create
        // =========================================================

        [PermissionAuthorize("User.Create")]
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadRoles();

            return View(new RegisterViewModel());
        }


        // =========================================================
        // CREATE - POST
        // Permission: User.Create
        // =========================================================

        [PermissionAuthorize("User.Create")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            RegisterViewModel model)
        {
            await LoadRoles();


            if (!ModelState.IsValid)
            {
                return View(model);
            }


            // Validate role
            var selectedRole =
                await _context.Roles
                    .FirstOrDefaultAsync(
                        r => r.Id == model.RoleId);


            if (selectedRole == null)
            {
                ModelState.AddModelError(
                    "RoleId",
                    "Please select a valid role.");

                return View(model);
            }


            // Normalize email
            string email =
                model.Email.Trim().ToLower();


            // Normalize username
            string username =
                model.Username.Trim();


            // Check duplicate email
            bool emailExists =
                await _context.Users
                    .AnyAsync(u =>
                        u.Email.ToLower() == email);


            if (emailExists)
            {
                ModelState.AddModelError(
                    "Email",
                    "An account with this email already exists.");

                return View(model);
            }


            // Check duplicate username
            bool usernameExists =
                await _context.Users
                    .AnyAsync(u =>
                        u.Username == username);


            if (usernameExists)
            {
                ModelState.AddModelError(
                    "Username",
                    "This username is already taken.");

                return View(model);
            }


            // Generate employee ID
            string employeeId =
                "EMP" +
                DateTime.Now.ToString(
                    "yyyyMMddHHmmssfff");


            var user = new User
            {
                EmployeeId = employeeId,

                FirstName =
                    model.FirstName.Trim(),

                LastName =
                    model.LastName.Trim(),

                Email = email,

                Username = username,

                PasswordHash =
                    _passwordService.HashPassword(
                        model.Password),

                Department = "General",

                RoleId = selectedRole.Id,

                IsActive = true,

                CreatedDate = DateTime.Now
            };


            _context.Users.Add(user);

            await _context.SaveChangesAsync();


            TempData["SuccessMessage"] =
                "User created successfully.";


            return RedirectToAction(nameof(Index));
        }


        // =========================================================
        // EDIT - GET
        // Permission: User.Edit
        // =========================================================

        [PermissionAuthorize("User.Edit")]
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }


            var user = await _context.Users
                .FirstOrDefaultAsync(
                    u => u.Id == id);


            if (user == null)
            {
                return NotFound();
            }


            await LoadRoles();


            ViewBag.UserId = user.Id;


            var model = new RegisterViewModel
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                Username = user.Username,
                RoleId = user.RoleId,

                Password = string.Empty,
                ConfirmPassword = string.Empty
            };


            return View(model);
        }


        // =========================================================
        // EDIT - POST
        // Permission: User.Edit
        // =========================================================

        [PermissionAuthorize("User.Edit")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            RegisterViewModel model)
        {
            await LoadRoles();


            // Password is optional during edit.
            // Only validate password fields when
            // the user actually entered a new password.
            if (string.IsNullOrWhiteSpace(model.Password))
            {
                ModelState.Remove("Password");
                ModelState.Remove("ConfirmPassword");
            }


            if (!ModelState.IsValid)
            {
                ViewBag.UserId = id;

                return View(model);
            }


            var user = await _context.Users
                .FirstOrDefaultAsync(
                    u => u.Id == id);


            if (user == null)
            {
                return NotFound();
            }


            // Validate role
            var selectedRole =
                await _context.Roles
                    .FirstOrDefaultAsync(
                        r => r.Id == model.RoleId);


            if (selectedRole == null)
            {
                ModelState.AddModelError(
                    "RoleId",
                    "Please select a valid role.");

                ViewBag.UserId = id;

                return View(model);
            }


            // Normalize email
            string email =
                model.Email.Trim().ToLower();


            // Normalize username
            string username =
                model.Username.Trim();


            // Check duplicate email
            bool duplicateEmail =
                await _context.Users
                    .AnyAsync(u =>
                        u.Email.ToLower() == email &&
                        u.Id != id);


            if (duplicateEmail)
            {
                ModelState.AddModelError(
                    "Email",
                    "Another user already uses this email.");

                ViewBag.UserId = id;

                return View(model);
            }


            // Check duplicate username
            bool duplicateUsername =
                await _context.Users
                    .AnyAsync(u =>
                        u.Username == username &&
                        u.Id != id);


            if (duplicateUsername)
            {
                ModelState.AddModelError(
                    "Username",
                    "Another user already uses this username.");

                ViewBag.UserId = id;

                return View(model);
            }


            // Update user information
            user.FirstName =
                model.FirstName.Trim();

            user.LastName =
                model.LastName.Trim();

            user.Email = email;

            user.Username = username;

            user.RoleId = selectedRole.Id;


            // Update password only when supplied
            if (!string.IsNullOrWhiteSpace(
                    model.Password))
            {
                user.PasswordHash =
                    _passwordService.HashPassword(
                        model.Password);
            }


            user.UpdatedDate =
                DateTime.Now;


            await _context.SaveChangesAsync();


            TempData["SuccessMessage"] =
                "User updated successfully.";


            return RedirectToAction(nameof(Index));
        }


        // =========================================================
        // TOGGLE STATUS
        // Permission: User.Edit
        // =========================================================

        [PermissionAuthorize("User.Edit")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(
            int id)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(
                    u => u.Id == id);


            if (user == null)
            {
                return NotFound();
            }


            // Prevent current user from
            // deactivating their own account.
            var currentUserEmail =
                User.FindFirstValue(
                    ClaimTypes.Email);


            if (!string.IsNullOrWhiteSpace(
                    currentUserEmail) &&
                user.Email.Equals(
                    currentUserEmail,
                    StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] =
                    "You cannot deactivate your own account.";

                return RedirectToAction(nameof(Index));
            }


            user.IsActive = !user.IsActive;

            user.UpdatedDate =
                DateTime.Now;


            await _context.SaveChangesAsync();


            TempData["SuccessMessage"] =
                user.IsActive
                    ? "User activated successfully."
                    : "User deactivated successfully.";


            return RedirectToAction(nameof(Index));
        }


        // =========================================================
        // DELETE - GET
        // Permission: User.Delete
        // =========================================================

        [PermissionAuthorize("User.Delete")]
        [HttpGet]
        public async Task<IActionResult> Delete(
            int? id)
        {
            if (id == null)
            {
                return NotFound();
            }


            var user = await _context.Users
                .Include(u => u.Role)

                .Include(u => u.AssetAssignments)
                    .ThenInclude(a => a.Asset)
                        .ThenInclude(a => a!.Category)

                .FirstOrDefaultAsync(
                    u => u.Id == id);


            if (user == null)
            {
                return NotFound();
            }


            return View(user);
        }


        // =========================================================
        // DELETE - POST
        // Permission: User.Delete
        // =========================================================

        [PermissionAuthorize("User.Delete")]
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
            int id)
        {
            var user = await _context.Users
                .Include(u => u.AssetAssignments)
                .FirstOrDefaultAsync(
                    u => u.Id == id);


            if (user == null)
            {
                return NotFound();
            }


            // Prevent deleting current user
            var currentUserEmail =
                User.FindFirstValue(
                    ClaimTypes.Email);


            if (!string.IsNullOrWhiteSpace(
                    currentUserEmail) &&
                user.Email.Equals(
                    currentUserEmail,
                    StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] =
                    "You cannot delete your own account.";

                return RedirectToAction(nameof(Index));
            }


            // Prevent deletion when active
            // assets are assigned
            bool hasActiveAssignments =
                user.AssetAssignments.Any(
                    a => a.IsActive);


            if (hasActiveAssignments)
            {
                TempData["ErrorMessage"] =
                    "This user has active asset assignments. " +
                    "Return or transfer the assigned assets " +
                    "before deleting the user.";

                return RedirectToAction(nameof(Index));
            }


            _context.Users.Remove(user);

            await _context.SaveChangesAsync();


            TempData["SuccessMessage"] =
                "User deleted successfully.";


            return RedirectToAction(nameof(Index));
        }


        // =========================================================
        // LOAD ROLES
        // =========================================================

        private async Task LoadRoles()
        {
            ViewBag.Roles =
                await _context.Roles
                    .OrderBy(r => r.Name)
                    .ToListAsync();
        }
    }
}