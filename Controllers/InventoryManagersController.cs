using System;
using System.Linq;
using System.Threading.Tasks;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Data.Services;
using InventoryManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Controllers
{
    [Authorize]
    public class InventoryManagersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly PasswordService _passwordService;

        public InventoryManagersController(
            ApplicationDbContext context,
            PasswordService passwordService)
        {
            _context = context;
            _passwordService = passwordService;
        }


        // ============================================================
        // CHECK ASSET MANAGER
        // ============================================================

        private bool IsAssetManager()
        {
            return User.FindFirst("AccountType")?.Value
                   == "AssetManager";
        }


        // ============================================================
        // INDEX
        // Asset Manager only
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (!IsAssetManager())
            {
                return Forbid();
            }

            var inventoryManagers =
                await _context.InventoryManagers
                    .Include(im => im.User)
                        .ThenInclude(u => u!.Role)
                    .OrderBy(im => im.User!.FirstName)
                    .ThenBy(im => im.User!.LastName)
                    .ToListAsync();

            return View(inventoryManagers);
        }


        // ============================================================
        // DETAILS
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (!IsAssetManager())
            {
                return Forbid();
            }

            if (id == null)
            {
                return NotFound();
            }

            var inventoryManager =
                await _context.InventoryManagers
                    .Include(im => im.User)
                        .ThenInclude(u => u!.Role)
                    .FirstOrDefaultAsync(
                        im => im.Id == id);

            if (inventoryManager == null)
            {
                return NotFound();
            }

            return View(inventoryManager);
        }


        // ============================================================
        // CREATE - GET
        // ============================================================

        [HttpGet]
        public IActionResult Create()
        {
            if (!IsAssetManager())
            {
                return Forbid();
            }

            return View();
        }


        // ============================================================
        // CREATE - POST
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            string firstName,
            string lastName,
            string email,
            string username,
            string password,
            string confirmPassword,
            string? mobileNumber,
            string? department)
        {
            if (!IsAssetManager())
            {
                return Forbid();
            }

            // --------------------------------------------------------
            // VALIDATION
            // --------------------------------------------------------

            firstName = firstName?.Trim() ?? "";
            lastName = lastName?.Trim() ?? "";
            email = email?.Trim().ToLower() ?? "";
            username = username?.Trim() ?? "";
            mobileNumber = mobileNumber?.Trim();
            department = department?.Trim();

            if (string.IsNullOrWhiteSpace(firstName))
            {
                ModelState.AddModelError(
                    "firstName",
                    "First name is required.");
            }

            if (string.IsNullOrWhiteSpace(lastName))
            {
                ModelState.AddModelError(
                    "lastName",
                    "Last name is required.");
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                ModelState.AddModelError(
                    "email",
                    "Email is required.");
            }

            if (string.IsNullOrWhiteSpace(username))
            {
                ModelState.AddModelError(
                    "username",
                    "Username is required.");
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError(
                    "password",
                    "Password is required.");
            }
            else if (password.Length < 8)
            {
                ModelState.AddModelError(
                    "password",
                    "Password must contain at least 8 characters.");
            }

            if (password != confirmPassword)
            {
                ModelState.AddModelError(
                    "confirmPassword",
                    "Passwords do not match.");
            }


            // --------------------------------------------------------
            // DUPLICATE EMAIL
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(email))
            {
                bool emailExists =
                    await _context.Users
                        .AnyAsync(u =>
                            u.Email.ToLower() == email);

                if (emailExists)
                {
                    ModelState.AddModelError(
                        "email",
                        "An account with this email already exists.");
                }
            }


            // --------------------------------------------------------
            // DUPLICATE USERNAME
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(username))
            {
                bool usernameExists =
                    await _context.Users
                        .AnyAsync(u =>
                            u.Username == username);

                if (usernameExists)
                {
                    ModelState.AddModelError(
                        "username",
                        "This username is already taken.");
                }
            }


            if (!ModelState.IsValid)
            {
                return View();
            }


            // --------------------------------------------------------
            // FIND INVENTORY EXECUTIVE ROLE
            // --------------------------------------------------------

            var inventoryExecutiveRole =
                await _context.Roles
                    .FirstOrDefaultAsync(
                        r => r.Name == "Inventory Executive");

            if (inventoryExecutiveRole == null)
            {
                ModelState.AddModelError(
                    "",
                    "Inventory Executive role was not found.");

                return View();
            }


            // --------------------------------------------------------
            // CREATE EMPLOYEE ID
            // --------------------------------------------------------

            string employeeId =
                "EMP" +
                DateTime.Now.ToString(
                    "yyyyMMddHHmmssfff");


            // --------------------------------------------------------
            // CREATE USER
            // --------------------------------------------------------

            var user = new User
            {
                EmployeeId = employeeId,

                FirstName = firstName,

                LastName = lastName,

                Email = email,

                Username = username,

                PasswordHash =
                    _passwordService.HashPassword(
                        password),

                MobileNumber = mobileNumber,

                Department =
                    string.IsNullOrWhiteSpace(department)
                        ? "General"
                        : department,

                RoleId =
                    inventoryExecutiveRole.Id,

                IsActive = true,

                CreatedDate =
                    DateTime.Now
            };


            _context.Users.Add(user);

            await _context.SaveChangesAsync();


            // --------------------------------------------------------
            // CREATE INVENTORY MANAGER MAPPING
            // --------------------------------------------------------

            var inventoryManager =
                new InventoryManager
                {
                    UserId = user.Id,

                    IsActive = true,

                    CreatedDate =
                        DateTime.Now
                };


            _context.InventoryManagers.Add(
                inventoryManager);

            await _context.SaveChangesAsync();


            TempData["SuccessMessage"] =
                "Inventory Executive account created successfully.";


            return RedirectToAction(
                nameof(Index));
        }


        // ============================================================
        // EDIT - GET
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (!IsAssetManager())
            {
                return Forbid();
            }

            if (id == null)
            {
                return NotFound();
            }

            var inventoryManager =
                await _context.InventoryManagers
                    .Include(im => im.User)
                    .FirstOrDefaultAsync(
                        im => im.Id == id);

            if (inventoryManager == null)
            {
                return NotFound();
            }

            return View(inventoryManager);
        }


        // ============================================================
        // EDIT - POST
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            string firstName,
            string lastName,
            string email,
            string username,
            string? mobileNumber,
            string? department,
            bool isActive)
        {
            if (!IsAssetManager())
            {
                return Forbid();
            }

            var inventoryManager =
                await _context.InventoryManagers
                    .Include(im => im.User)
                    .FirstOrDefaultAsync(
                        im => im.Id == id);

            if (inventoryManager == null ||
                inventoryManager.User == null)
            {
                return NotFound();
            }

            var user = inventoryManager.User;


            // --------------------------------------------------------
            // NORMALIZE
            // --------------------------------------------------------

            firstName = firstName?.Trim() ?? "";
            lastName = lastName?.Trim() ?? "";
            email = email?.Trim().ToLower() ?? "";
            username = username?.Trim() ?? "";
            mobileNumber = mobileNumber?.Trim();
            department = department?.Trim();


            // --------------------------------------------------------
            // VALIDATION
            // --------------------------------------------------------

            if (string.IsNullOrWhiteSpace(firstName))
            {
                ModelState.AddModelError(
                    "firstName",
                    "First name is required.");
            }

            if (string.IsNullOrWhiteSpace(lastName))
            {
                ModelState.AddModelError(
                    "lastName",
                    "Last name is required.");
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                ModelState.AddModelError(
                    "email",
                    "Email is required.");
            }

            if (string.IsNullOrWhiteSpace(username))
            {
                ModelState.AddModelError(
                    "username",
                    "Username is required.");
            }


            // --------------------------------------------------------
            // DUPLICATE EMAIL
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(email))
            {
                bool duplicateEmail =
                    await _context.Users
                        .AnyAsync(u =>
                            u.Email.ToLower() == email &&
                            u.Id != user.Id);

                if (duplicateEmail)
                {
                    ModelState.AddModelError(
                        "email",
                        "Another account already uses this email.");
                }
            }


            // --------------------------------------------------------
            // DUPLICATE USERNAME
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(username))
            {
                bool duplicateUsername =
                    await _context.Users
                        .AnyAsync(u =>
                            u.Username == username &&
                            u.Id != user.Id);

                if (duplicateUsername)
                {
                    ModelState.AddModelError(
                        "username",
                        "Another account already uses this username.");
                }
            }


            if (!ModelState.IsValid)
            {
                return View(inventoryManager);
            }


            // --------------------------------------------------------
            // UPDATE USER
            // --------------------------------------------------------

            user.FirstName =
                firstName;

            user.LastName =
                lastName;

            user.Email =
                email;

            user.Username =
                username;

            user.MobileNumber =
                mobileNumber;

            user.Department =
                string.IsNullOrWhiteSpace(department)
                    ? "General"
                    : department;

            user.IsActive =
                isActive;

            user.UpdatedDate =
                DateTime.Now;


            // --------------------------------------------------------
            // UPDATE INVENTORY MANAGER MAPPING
            // --------------------------------------------------------

            inventoryManager.IsActive =
                isActive;


            await _context.SaveChangesAsync();


            TempData["SuccessMessage"] =
                "Inventory Executive updated successfully.";


            return RedirectToAction(
                nameof(Index));
        }


        // ============================================================
        // TOGGLE STATUS
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(
            int id)
        {
            if (!IsAssetManager())
            {
                return Forbid();
            }

            var inventoryManager =
                await _context.InventoryManagers
                    .Include(im => im.User)
                    .FirstOrDefaultAsync(
                        im => im.Id == id);

            if (inventoryManager == null ||
                inventoryManager.User == null)
            {
                return NotFound();
            }

            var user =
                inventoryManager.User;


            // --------------------------------------------------------
            // TOGGLE
            // --------------------------------------------------------

            bool newStatus =
                !inventoryManager.IsActive;


            inventoryManager.IsActive =
                newStatus;

            user.IsActive =
                newStatus;

            user.UpdatedDate =
                DateTime.Now;


            await _context.SaveChangesAsync();


            TempData["SuccessMessage"] =
                newStatus
                    ? "Inventory Executive activated successfully."
                    : "Inventory Executive deactivated successfully.";


            return RedirectToAction(
                nameof(Index));
        }


        // ============================================================
        // DELETE - GET
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (!IsAssetManager())
            {
                return Forbid();
            }

            if (id == null)
            {
                return NotFound();
            }

            var inventoryManager =
                await _context.InventoryManagers
                    .Include(im => im.User)
                        .ThenInclude(u => u!.Role)
                    .FirstOrDefaultAsync(
                        im => im.Id == id);

            if (inventoryManager == null)
            {
                return NotFound();
            }

            return View(inventoryManager);
        }


        // ============================================================
        // DELETE - POST
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
            int id)
        {
            if (!IsAssetManager())
            {
                return Forbid();
            }

            var inventoryManager =
                await _context.InventoryManagers
                    .Include(im => im.User)
                    .FirstOrDefaultAsync(
                        im => im.Id == id);

            if (inventoryManager == null ||
                inventoryManager.User == null)
            {
                return NotFound();
            }

            var user =
                inventoryManager.User;


            // --------------------------------------------------------
            // CHECK ACTIVE ASSET ASSIGNMENTS
            // --------------------------------------------------------
            // AssetAssignment uses IsActive in this project,
            // not Status.

            bool hasActiveAssignments =
                await _context.AssetAssignments
                    .AnyAsync(a =>
                        a.UserId == user.Id &&
                        a.IsActive);


            if (hasActiveAssignments)
            {
                TempData["ErrorMessage"] =
                    "This Inventory Executive cannot be deleted because active assets are assigned to this user.";

                return RedirectToAction(
                    nameof(Index));
            }


            // --------------------------------------------------------
            // DELETE INVENTORY MANAGER MAPPING
            // --------------------------------------------------------

            _context.InventoryManagers.Remove(
                inventoryManager);


            // --------------------------------------------------------
            // DELETE USER
            // --------------------------------------------------------

            _context.Users.Remove(
                user);


            await _context.SaveChangesAsync();


            TempData["SuccessMessage"] =
                "Inventory Executive account deleted successfully.";


            return RedirectToAction(
                nameof(Index));
        }
    }
}