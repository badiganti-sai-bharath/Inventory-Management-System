using InventoryManagementSystem.Authorization;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Controllers
{
    public class RolesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RolesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // ROLES
        // =========================================================

        // GET: Roles
        [PermissionAuthorize("Permission.View")]
        public async Task<IActionResult> Index()
        {
            var roles = await _context.Roles
                .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
                .OrderBy(r => r.Id)
                .ToListAsync();

            return View(roles);
        }

        // GET: Roles/Details/5
        [PermissionAuthorize("Permission.View")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var role = await _context.Roles
                .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
                .Include(r => r.Users)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (role == null)
            {
                return NotFound();
            }

            return View(role);
        }

        // GET: Roles/Permissions/5
        [PermissionAuthorize("Permission.View")]
        public async Task<IActionResult> Permissions(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var role = await _context.Roles
                .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (role == null)
            {
                return NotFound();
            }

            var permissions = await _context.Permissions
                .OrderBy(p => p.Name)
                .ToListAsync();

            ViewBag.Permissions = permissions;

            return View(role);
        }

        // =========================================================
        // ASSIGN PERMISSION
        // =========================================================

        // POST: Roles/AssignPermission
        [HttpPost]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("Permission.Create")]
        public async Task<IActionResult> AssignPermission(
            int roleId,
            int permissionId)
        {
            var role = await _context.Roles
                .FirstOrDefaultAsync(r => r.Id == roleId);

            var permission = await _context.Permissions
                .FirstOrDefaultAsync(p => p.Id == permissionId);

            if (role == null || permission == null)
            {
                return NotFound();
            }

            bool alreadyAssigned =
                await _context.RolePermissions.AnyAsync(
                    rp =>
                        rp.RoleId == roleId &&
                        rp.PermissionId == permissionId);

            if (!alreadyAssigned)
            {
                _context.RolePermissions.Add(
                    new RolePermission
                    {
                        RoleId = roleId,
                        PermissionId = permissionId
                    });

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    $"Permission '{permission.Name}' assigned successfully.";
            }
            else
            {
                TempData["Error"] =
                    "This permission is already assigned to the role.";
            }

            return RedirectToAction(
                nameof(Permissions),
                new { id = roleId });
        }

        // =========================================================
        // REMOVE PERMISSION
        // =========================================================

        // POST: Roles/RemovePermission
        [HttpPost]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("Permission.Delete")]
        public async Task<IActionResult> RemovePermission(
            int roleId,
            int permissionId)
        {
            var rolePermission =
                await _context.RolePermissions
                    .FirstOrDefaultAsync(
                        rp =>
                            rp.RoleId == roleId &&
                            rp.PermissionId == permissionId);

            if (rolePermission == null)
            {
                TempData["Error"] =
                    "Permission assignment was not found.";

                return RedirectToAction(
                    nameof(Permissions),
                    new { id = roleId });
            }

            _context.RolePermissions.Remove(rolePermission);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Permission removed successfully.";

            return RedirectToAction(
                nameof(Permissions),
                new { id = roleId });
        }

        // =========================================================
        // PERMISSION LIST
        // =========================================================

        // GET: Roles/PermissionsList
        [PermissionAuthorize("Permission.View")]
        public async Task<IActionResult> PermissionsList()
        {
            var permissions = await _context.Permissions
                .Include(p => p.RolePermissions)
                .ThenInclude(rp => rp.Role)
                .OrderBy(p => p.Name)
                .ToListAsync();

            return View(permissions);
        }

        // =========================================================
        // CREATE PERMISSION
        // =========================================================

        // GET: Roles/CreatePermission
        [PermissionAuthorize("Permission.Create")]
        public IActionResult CreatePermission()
        {
            return View();
        }

        // POST: Roles/CreatePermission
        [HttpPost]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("Permission.Create")]
        public async Task<IActionResult> CreatePermission(
            Permission permission)
        {
            if (await _context.Permissions
                .AnyAsync(p => p.Name == permission.Name))
            {
                ModelState.AddModelError(
                    "Name",
                    "A permission with this name already exists.");
            }

            if (!ModelState.IsValid)
            {
                return View(permission);
            }

            _context.Permissions.Add(permission);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Permission created successfully.";

            return RedirectToAction(
                nameof(PermissionsList));
        }

        // =========================================================
        // EDIT PERMISSION
        // =========================================================

        // GET: Roles/EditPermission/5
        [PermissionAuthorize("Permission.Edit")]
        public async Task<IActionResult> EditPermission(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var permission = await _context.Permissions
                .FindAsync(id);

            if (permission == null)
            {
                return NotFound();
            }

            return View(permission);
        }

        // POST: Roles/EditPermission/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("Permission.Edit")]
        public async Task<IActionResult> EditPermission(
            int id,
            Permission permission)
        {
            if (id != permission.Id)
            {
                return NotFound();
            }

            if (await _context.Permissions.AnyAsync(
                p =>
                    p.Id != id &&
                    p.Name == permission.Name))
            {
                ModelState.AddModelError(
                    "Name",
                    "A permission with this name already exists.");
            }

            if (!ModelState.IsValid)
            {
                return View(permission);
            }

            try
            {
                _context.Update(permission);

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Permission updated successfully.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Permissions
                    .AnyAsync(p => p.Id == id))
                {
                    return NotFound();
                }

                throw;
            }

            return RedirectToAction(
                nameof(PermissionsList));
        }

        // =========================================================
        // DELETE PERMISSION
        // =========================================================

        // GET: Roles/DeletePermission/5
        [PermissionAuthorize("Permission.Delete")]
        public async Task<IActionResult> DeletePermission(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var permission = await _context.Permissions
                .Include(p => p.RolePermissions)
                .ThenInclude(rp => rp.Role)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (permission == null)
            {
                return NotFound();
            }

            return View(permission);
        }

        // POST: Roles/DeletePermission/5
        [HttpPost, ActionName("DeletePermission")]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("Permission.Delete")]
        public async Task<IActionResult> DeletePermissionConfirmed(
            int id)
        {
            var permission = await _context.Permissions
                .Include(p => p.RolePermissions)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (permission == null)
            {
                return NotFound();
            }

            if (permission.RolePermissions.Any())
            {
                TempData["Error"] =
                    "This permission cannot be deleted because it is assigned to one or more roles.";

                return RedirectToAction(
                    nameof(PermissionsList));
            }

            _context.Permissions.Remove(permission);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Permission deleted successfully.";

            return RedirectToAction(
                nameof(PermissionsList));
        }
    }
}