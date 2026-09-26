using InventoryManagementSystem.Authorization;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Controllers
{
    public class OrganisationController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OrganisationController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ============================================================
        // INDEX
        // ============================================================

        // GET: Organisation
        [PermissionAuthorize("Organisation.View")]
        public async Task<IActionResult> Index(string? search)
        {
            var query = _context.Organisation
                .Include(o => o.Departments)
                .Include(o => o.Assets)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(o =>
                    (o.Name != null &&
                     o.Name.Contains(search)) ||

                    (o.Code != null &&
                     o.Code.Contains(search)) ||

                    (o.Address != null &&
                     o.Address.Contains(search)) ||

                    (o.City != null &&
                     o.City.Contains(search)) ||

                    (o.State != null &&
                     o.State.Contains(search)) ||

                    (o.Country != null &&
                     o.Country.Contains(search)) ||

                    (o.PostalCode != null &&
                     o.PostalCode.Contains(search)) ||

                    (o.ContactEmail != null &&
                     o.ContactEmail.Contains(search)) ||

                    (o.ContactNumber != null &&
                     o.ContactNumber.Contains(search))
                );
            }

            var organisations = await query
                .OrderBy(o => o.Name)
                .ToListAsync();

            return View(organisations);
        }


        // ============================================================
        // DETAILS
        // ============================================================

        // GET: Organisation/Details/5
        [PermissionAuthorize("Organisation.View")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var organisation = await _context.Organisation
                .Include(o => o.Departments)
                .Include(o => o.Assets)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (organisation == null)
            {
                return NotFound();
            }

            return View(organisation);
        }


        // ============================================================
        // CREATE - GET
        // ============================================================

        // GET: Organisation/Create
        [PermissionAuthorize("Organisation.Create")]
        public IActionResult Create()
        {
            var organisation = new Organisation
            {
                IsActive = true
            };

            return View(organisation);
        }


        // ============================================================
        // CREATE - POST
        // ============================================================

        // POST: Organisation/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("Organisation.Create")]
        public async Task<IActionResult> Create(
            Organisation organisation)
        {
            // Trim text values
            organisation.Name = organisation.Name?.Trim() ?? string.Empty;
            organisation.Code = organisation.Code?.Trim();

            // --------------------------------------------------------
            // Duplicate Organisation Name
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(organisation.Name))
            {
                bool nameExists = await _context.Organisation
                    .AnyAsync(o =>
                        o.Name.ToLower() ==
                        organisation.Name.ToLower());

                if (nameExists)
                {
                    ModelState.AddModelError(
                        "Name",
                        "An organisation with this name already exists.");
                }
            }

            // --------------------------------------------------------
            // Duplicate Organisation Code
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(organisation.Code))
            {
                bool codeExists = await _context.Organisation
                    .AnyAsync(o =>
                        o.Code != null &&
                        o.Code.ToLower() ==
                        organisation.Code.ToLower());

                if (codeExists)
                {
                    ModelState.AddModelError(
                        "Code",
                        "An organisation with this code already exists.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(organisation);
            }

            organisation.CreatedDate = DateTime.Today;

            _context.Organisation.Add(organisation);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Organisation created successfully.";

            return RedirectToAction(nameof(Index));
        }


        // ============================================================
        // EDIT - GET
        // ============================================================

        // GET: Organisation/Edit/5
        [PermissionAuthorize("Organisation.Edit")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var organisation = await _context.Organisation
                .FirstOrDefaultAsync(o => o.Id == id);

            if (organisation == null)
            {
                return NotFound();
            }

            return View(organisation);
        }


        // ============================================================
        // EDIT - POST
        // ============================================================

        // POST: Organisation/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("Organisation.Edit")]
        public async Task<IActionResult> Edit(
            int id,
            Organisation organisation)
        {
            if (id != organisation.Id)
            {
                return NotFound();
            }

            // Trim values
            organisation.Name =
                organisation.Name?.Trim() ?? string.Empty;

            organisation.Code =
                organisation.Code?.Trim();


            // --------------------------------------------------------
            // Duplicate Organisation Name
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(organisation.Name))
            {
                bool nameExists = await _context.Organisation
                    .AnyAsync(o =>
                        o.Id != id &&
                        o.Name.ToLower() ==
                        organisation.Name.ToLower());

                if (nameExists)
                {
                    ModelState.AddModelError(
                        "Name",
                        "An organisation with this name already exists.");
                }
            }


            // --------------------------------------------------------
            // Duplicate Organisation Code
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(organisation.Code))
            {
                bool codeExists = await _context.Organisation
                    .AnyAsync(o =>
                        o.Id != id &&
                        o.Code != null &&
                        o.Code.ToLower() ==
                        organisation.Code.ToLower());

                if (codeExists)
                {
                    ModelState.AddModelError(
                        "Code",
                        "An organisation with this code already exists.");
                }
            }


            if (!ModelState.IsValid)
            {
                return View(organisation);
            }


            try
            {
                var existingOrganisation =
                    await _context.Organisation
                        .FirstOrDefaultAsync(o => o.Id == id);

                if (existingOrganisation == null)
                {
                    return NotFound();
                }


                // ----------------------------------------------------
                // Update Basic Information
                // ----------------------------------------------------

                existingOrganisation.Name =
                    organisation.Name;

                existingOrganisation.Code =
                    organisation.Code;


                // ----------------------------------------------------
                // Update Address
                // ----------------------------------------------------

                existingOrganisation.Address =
                    organisation.Address;

                existingOrganisation.City =
                    organisation.City;

                existingOrganisation.State =
                    organisation.State;

                existingOrganisation.Country =
                    organisation.Country;

                existingOrganisation.PostalCode =
                    organisation.PostalCode;


                // ----------------------------------------------------
                // Update Contact Information
                // ----------------------------------------------------

                existingOrganisation.ContactEmail =
                    organisation.ContactEmail;

                existingOrganisation.ContactNumber =
                    organisation.ContactNumber;

                existingOrganisation.Website =
                    organisation.Website;


                // ----------------------------------------------------
                // Update Status
                // ----------------------------------------------------

                existingOrganisation.IsActive =
                    organisation.IsActive;


                await _context.SaveChangesAsync();


                TempData["SuccessMessage"] =
                    "Organisation updated successfully.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Organisation
                    .AnyAsync(o => o.Id == id))
                {
                    return NotFound();
                }

                throw;
            }


            return RedirectToAction(nameof(Index));
        }


        // ============================================================
        // TOGGLE STATUS
        // ============================================================

        // POST: Organisation/ToggleStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("Organisation.Edit")]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var organisation =
                await _context.Organisation
                    .FirstOrDefaultAsync(o => o.Id == id);

            if (organisation == null)
            {
                return NotFound();
            }

            organisation.IsActive =
                !organisation.IsActive;

            await _context.SaveChangesAsync();


            if (organisation.IsActive)
            {
                TempData["SuccessMessage"] =
                    "Organisation activated successfully.";
            }
            else
            {
                TempData["SuccessMessage"] =
                    "Organisation deactivated successfully.";
            }


            return RedirectToAction(nameof(Index));
        }


        // ============================================================
        // DELETE - GET
        // ============================================================

        // GET: Organisation/Delete/5
        [PermissionAuthorize("Organisation.Delete")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var organisation = await _context.Organisation
                .Include(o => o.Departments)
                .Include(o => o.Assets)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (organisation == null)
            {
                return NotFound();
            }

            return View(organisation);
        }


        // ============================================================
        // DELETE - POST
        // ============================================================

        // POST: Organisation/Delete/5
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("Organisation.Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var organisation =
                await _context.Organisation
                    .Include(o => o.Departments)
                    .Include(o => o.Assets)
                    .FirstOrDefaultAsync(o => o.Id == id);

            if (organisation == null)
            {
                return NotFound();
            }


            // --------------------------------------------------------
            // Prevent deletion when departments exist
            // --------------------------------------------------------

            if (organisation.Departments != null &&
                organisation.Departments.Any())
            {
                TempData["ErrorMessage"] =
                    "This organisation cannot be deleted because it has associated departments. Deactivate it instead.";

                return RedirectToAction(
                    nameof(Delete),
                    new { id });
            }


            // --------------------------------------------------------
            // Prevent deletion when assets exist
            // --------------------------------------------------------

            if (organisation.Assets != null &&
                organisation.Assets.Any())
            {
                TempData["ErrorMessage"] =
                    "This organisation cannot be deleted because it has associated assets. Deactivate it instead.";

                return RedirectToAction(
                    nameof(Delete),
                    new { id });
            }


            // --------------------------------------------------------
            // Delete Organisation
            // --------------------------------------------------------

            _context.Organisation.Remove(organisation);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Organisation deleted successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}