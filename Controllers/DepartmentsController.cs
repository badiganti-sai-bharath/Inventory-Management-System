using InventoryManagementSystem.Authorization;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Controllers
{
    public class DepartmentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DepartmentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ============================================================
        // INDEX
        // ============================================================

        // GET: Departments
        [PermissionAuthorize("Department.View")]
        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            int? organisationId)
        {
            var query = _context.Departments
                .Include(d => d.Organisation)
                .Include(d => d.Users)
                .Include(d => d.Assets)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(d =>
                    d.Name.Contains(search) ||
                    (d.Organisation != null &&
                     d.Organisation.Name.Contains(search)));
            }

            if (organisationId.HasValue)
            {
                query = query.Where(d =>
                    d.OrganisationId == organisationId.Value);
            }

            var departments = await query
                .OrderBy(d => d.Organisation != null
                    ? d.Organisation.Name
                    : string.Empty)
                .ThenBy(d => d.Name)
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.OrganisationId = organisationId;

            await LoadOrganisation();

            return View(departments);
        }


        // ============================================================
        // DETAILS
        // ============================================================

        // GET: Departments/Details/5
        [PermissionAuthorize("Department.View")]
        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var department = await _context.Departments
                .Include(d => d.Organisation)
                .Include(d => d.Users)
                .Include(d => d.Assets)
                    .ThenInclude(a => a.Category)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (department == null)
            {
                return NotFound();
            }

            return View(department);
        }


        // ============================================================
        // CREATE - GET
        // ============================================================

        // GET: Departments/Create
        [PermissionAuthorize("Department.Create")]
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadOrganisation();

            return View(new Department
            {
                IsActive = true
            });
        }


        // ============================================================
        // CREATE - POST
        // ============================================================

        // POST: Departments/Create
        [PermissionAuthorize("Department.Create")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Department department)
        {
            department.Name =
                department.Name?.Trim() ?? string.Empty;

            // --------------------------------------------------------
            // Validate selected organisation
            // --------------------------------------------------------

            var organisation =
                await _context.Organisation
                    .FirstOrDefaultAsync(o =>
                        o.Id == department.OrganisationId &&
                        o.IsActive);

            if (organisation == null)
            {
                ModelState.AddModelError(
                    "OrganisationId",
                    "Please select a valid active organisation.");
            }


            // --------------------------------------------------------
            // Check duplicate department
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(department.Name) &&
                organisation != null)
            {
                bool duplicate =
                    await _context.Departments.AnyAsync(d =>
                        d.OrganisationId ==
                            department.OrganisationId &&
                        d.Name.ToLower() ==
                            department.Name.ToLower());

                if (duplicate)
                {
                    ModelState.AddModelError(
                        "Name",
                        "A department with this name already exists in the selected organisation.");
                }
            }


            if (!ModelState.IsValid)
            {
                await LoadOrganisation();
                return View(department);
            }


            // --------------------------------------------------------
            // Save
            // --------------------------------------------------------

            department.CreatedDate = DateTime.Now;
            department.IsActive = true;

            _context.Departments.Add(department);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Department created successfully.";

            return RedirectToAction(nameof(Index));
        }


        // ============================================================
        // EDIT - GET
        // ============================================================

        // GET: Departments/Edit/5
        [PermissionAuthorize("Department.Edit")]
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var department =
                await _context.Departments
                    .FirstOrDefaultAsync(d => d.Id == id);

            if (department == null)
            {
                return NotFound();
            }

            await LoadOrganisation();

            return View(department);
        }


        // ============================================================
        // EDIT - POST
        // ============================================================

        // POST: Departments/Edit/5
        [PermissionAuthorize("Department.Edit")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            Department department)
        {
            if (id != department.Id)
            {
                return NotFound();
            }

            department.Name =
                department.Name?.Trim() ?? string.Empty;


            // --------------------------------------------------------
            // Validate selected organisation
            // --------------------------------------------------------

            var organisation =
                await _context.Organisation
                    .FirstOrDefaultAsync(o =>
                        o.Id == department.OrganisationId &&
                        o.IsActive);

            if (organisation == null)
            {
                ModelState.AddModelError(
                    "OrganisationId",
                    "Please select a valid active organisation.");
            }


            // --------------------------------------------------------
            // Check duplicate
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(department.Name) &&
                organisation != null)
            {
                bool duplicate =
                    await _context.Departments.AnyAsync(d =>
                        d.Id != id &&
                        d.OrganisationId ==
                            department.OrganisationId &&
                        d.Name.ToLower() ==
                            department.Name.ToLower());

                if (duplicate)
                {
                    ModelState.AddModelError(
                        "Name",
                        "Another department with this name already exists in the selected organisation.");
                }
            }


            if (!ModelState.IsValid)
            {
                await LoadOrganisation();
                return View(department);
            }


            // --------------------------------------------------------
            // Find existing department
            // --------------------------------------------------------

            var existingDepartment =
                await _context.Departments
                    .FirstOrDefaultAsync(d => d.Id == id);

            if (existingDepartment == null)
            {
                return NotFound();
            }


            // --------------------------------------------------------
            // Update fields
            // --------------------------------------------------------

            existingDepartment.Name =
                department.Name;

            existingDepartment.OrganisationId =
                department.OrganisationId;

            existingDepartment.IsActive =
                department.IsActive;


            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Department updated successfully.";

            return RedirectToAction(nameof(Index));
        }


        // ============================================================
        // TOGGLE STATUS
        // ============================================================

        // POST: Departments/ToggleStatus/5
        [PermissionAuthorize("Department.Edit")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var department =
                await _context.Departments
                    .FirstOrDefaultAsync(d => d.Id == id);

            if (department == null)
            {
                return NotFound();
            }

            department.IsActive =
                !department.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                department.IsActive
                    ? "Department activated successfully."
                    : "Department deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }


        // ============================================================
        // DELETE - GET
        // ============================================================

        // GET: Departments/Delete/5
        [PermissionAuthorize("Department.Delete")]
        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var department =
                await _context.Departments
                    .Include(d => d.Organisation)
                    .Include(d => d.Users)
                    .Include(d => d.Assets)
                    .FirstOrDefaultAsync(d => d.Id == id);

            if (department == null)
            {
                return NotFound();
            }

            return View(department);
        }


        // ============================================================
        // DELETE - POST
        // ============================================================

        // POST: Departments/Delete/5
        [PermissionAuthorize("Department.Delete")]
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var department =
                await _context.Departments
                    .Include(d => d.Users)
                    .Include(d => d.Assets)
                    .FirstOrDefaultAsync(d => d.Id == id);

            if (department == null)
            {
                return NotFound();
            }


            // --------------------------------------------------------
            // Prevent deletion if users exist
            // --------------------------------------------------------

            if (department.Users != null &&
                department.Users.Any())
            {
                TempData["ErrorMessage"] =
                    "This department cannot be deleted because users are associated with it. Deactivate it instead.";

                return RedirectToAction(
                    nameof(Delete),
                    new { id });
            }


            // --------------------------------------------------------
            // Prevent deletion if assets exist
            // --------------------------------------------------------

            if (department.Assets != null &&
                department.Assets.Any())
            {
                TempData["ErrorMessage"] =
                    "This department cannot be deleted because assets are associated with it. Deactivate it instead.";

                return RedirectToAction(
                    nameof(Delete),
                    new { id });
            }


            // --------------------------------------------------------
            // Delete
            // --------------------------------------------------------

            _context.Departments.Remove(department);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Department deleted successfully.";

            return RedirectToAction(nameof(Index));
        }


        // ============================================================
        // LOAD ACTIVE ORGANISATIONS
        // ============================================================

        private async Task LoadOrganisation()
        {
            ViewBag.Organisation =
                await _context.Organisation
                    .Where(o => o.IsActive)
                    .OrderBy(o => o.Name)
                    .ToListAsync();
        }
    }
}