using InventoryManagementSystem.Authorization;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Controllers
{
    public class AssetAssignmentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AssetAssignmentsController(
            ApplicationDbContext context)
        {
            _context = context;
        }


        // =========================================================
        // INDEX
        // Permission: Assignment.View
        // =========================================================

        [PermissionAuthorize("Assignment.View")]
        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            string? status)
        {
            var query = _context.AssetAssignments
                .Include(a => a.Asset)
                    .ThenInclude(a => a!.Category)
                .Include(a => a.User)
                .AsQueryable();


            // -----------------------------------------------------
            // SEARCH
            // -----------------------------------------------------

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(a =>
                    (a.Asset != null &&
                     (
                         a.Asset.AssetCode.Contains(search) ||
                         a.Asset.Name.Contains(search)
                     ))
                    ||
                    (a.User != null &&
                     (
                         a.User.FirstName.Contains(search) ||
                         a.User.LastName.Contains(search) ||
                         a.User.Email.Contains(search)
                     ))
                );
            }


            // -----------------------------------------------------
            // STATUS FILTER
            // -----------------------------------------------------

            if (!string.IsNullOrWhiteSpace(status))
            {
                if (status == "Active")
                {
                    query = query.Where(a => a.IsActive);
                }
                else if (status == "Returned")
                {
                    query = query.Where(a => !a.IsActive);
                }
            }


            var assignments = await query
                .OrderByDescending(a => a.AssignmentDate)
                .ToListAsync();


            ViewBag.Search = search;
            ViewBag.Status = status;


            return View(assignments);
        }


        // =========================================================
        // DETAILS
        // Permission: Assignment.View
        // =========================================================

        [PermissionAuthorize("Assignment.View")]
        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }


            var assignment = await _context.AssetAssignments
                .Include(a => a.Asset)
                    .ThenInclude(a => a!.Category)
                .Include(a => a.Asset)
                    .ThenInclude(a => a!.Organisation)
                .Include(a => a.Asset)
                    .ThenInclude(a => a!.Department)
                .Include(a => a.User)
                    .ThenInclude(u => u!.Role)
                .FirstOrDefaultAsync(a => a.Id == id);


            if (assignment == null)
            {
                return NotFound();
            }


            return View(assignment);
        }


        // =========================================================
        // CREATE - GET
        // Permission: Assignment.Create
        // =========================================================

        [PermissionAuthorize("Assignment.Create")]
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();


            var assignment = new AssetAssignment
            {
                AssignmentDate = DateTime.Now,
                IsActive = true
            };


            return View(assignment);
        }


        // =========================================================
        // CREATE - POST
        // Permission: Assignment.Create
        // =========================================================

        [PermissionAuthorize("Assignment.Create")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            AssetAssignment assignment)
        {
            if (!ModelState.IsValid)
            {
                await LoadDropdowns();

                return View(assignment);
            }


            // -----------------------------------------------------
            // FIND SELECTED ASSET
            // -----------------------------------------------------

            var asset = await _context.Assets
                .FirstOrDefaultAsync(a =>
                    a.Id == assignment.AssetId);


            if (asset == null)
            {
                ModelState.AddModelError(
                    "AssetId",
                    "The selected asset does not exist.");

                await LoadDropdowns();

                return View(assignment);
            }


            // -----------------------------------------------------
            // ONLY AVAILABLE ASSETS CAN BE ASSIGNED
            // -----------------------------------------------------

            if (asset.Status != "Available")
            {
                ModelState.AddModelError(
                    "AssetId",
                    "Only available assets can be assigned.");

                await LoadDropdowns();

                return View(assignment);
            }


            // -----------------------------------------------------
            // FIND ACTIVE USER
            // -----------------------------------------------------

            var user = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.Id == assignment.UserId &&
                    u.IsActive);


            if (user == null)
            {
                ModelState.AddModelError(
                    "UserId",
                    "Please select a valid active user.");

                await LoadDropdowns();

                return View(assignment);
            }


            // -----------------------------------------------------
            // CHECK ACTIVE ASSIGNMENT
            // -----------------------------------------------------

            bool alreadyAssigned =
                await _context.AssetAssignments
                    .AnyAsync(a =>
                        a.AssetId == assignment.AssetId &&
                        a.IsActive);


            if (alreadyAssigned)
            {
                ModelState.AddModelError(
                    "AssetId",
                    "This asset is already assigned to a user.");

                await LoadDropdowns();

                return View(assignment);
            }


            // -----------------------------------------------------
            // SET ASSIGNMENT VALUES
            // -----------------------------------------------------

            assignment.AssignmentDate =
                assignment.AssignmentDate == default
                    ? DateTime.Now
                    : assignment.AssignmentDate;

            assignment.ReturnDate = null;

            assignment.IsActive = true;


            // -----------------------------------------------------
            // UPDATE ASSET STATUS
            // -----------------------------------------------------

            asset.Status = "Assigned";

            asset.UpdatedDate = DateTime.Now;


            // -----------------------------------------------------
            // ADD ASSIGNMENT
            // -----------------------------------------------------

            _context.AssetAssignments.Add(assignment);


            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(
                    "",
                    "Unable to assign the asset. Please check the asset and assignment information.");

                await LoadDropdowns();

                return View(assignment);
            }


            TempData["SuccessMessage"] =
                "Asset assigned successfully.";


            return RedirectToAction(nameof(Index));
        }


        // =========================================================
        // EDIT - GET
        // Permission: Assignment.Edit
        // =========================================================

        [PermissionAuthorize("Assignment.Edit")]
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }


            var assignment =
                await _context.AssetAssignments
                    .FirstOrDefaultAsync(a => a.Id == id);


            if (assignment == null)
            {
                return NotFound();
            }


            // -----------------------------------------------------
            // RETURNED ASSIGNMENTS CANNOT BE EDITED
            // -----------------------------------------------------

            if (!assignment.IsActive)
            {
                TempData["ErrorMessage"] =
                    "A returned assignment cannot be edited.";

                return RedirectToAction(nameof(Index));
            }


            await LoadUsers();


            return View(assignment);
        }


        // =========================================================
        // EDIT - POST
        // Permission: Assignment.Edit
        // =========================================================

        [PermissionAuthorize("Assignment.Edit")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            AssetAssignment assignment)
        {
            if (id != assignment.Id)
            {
                return NotFound();
            }


            if (!ModelState.IsValid)
            {
                await LoadUsers();

                return View(assignment);
            }


            var existingAssignment =
                await _context.AssetAssignments
                    .FirstOrDefaultAsync(a => a.Id == id);


            if (existingAssignment == null)
            {
                return NotFound();
            }


            // -----------------------------------------------------
            // RETURNED ASSIGNMENTS CANNOT BE EDITED
            // -----------------------------------------------------

            if (!existingAssignment.IsActive)
            {
                TempData["ErrorMessage"] =
                    "A returned assignment cannot be edited.";

                return RedirectToAction(nameof(Index));
            }


            // -----------------------------------------------------
            // CHECK USER
            // -----------------------------------------------------

            var user = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.Id == assignment.UserId &&
                    u.IsActive);


            if (user == null)
            {
                ModelState.AddModelError(
                    "UserId",
                    "Please select a valid active user.");

                await LoadUsers();

                return View(assignment);
            }


            // -----------------------------------------------------
            // UPDATE ASSIGNMENT
            // -----------------------------------------------------

            existingAssignment.UserId =
                assignment.UserId;

            existingAssignment.AssignmentDate =
                assignment.AssignmentDate;

            existingAssignment.Remarks =
                assignment.Remarks;


            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(
                    "",
                    "Unable to update the assignment.");

                await LoadUsers();

                return View(assignment);
            }


            TempData["SuccessMessage"] =
                "Assignment updated successfully.";


            return RedirectToAction(nameof(Index));
        }


        // =========================================================
        // RETURN
        // Permission: Assignment.Return
        // =========================================================

        [PermissionAuthorize("Assignment.Return")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Return(int id)
        {
            // -----------------------------------------------------
            // FIND ASSIGNMENT
            // -----------------------------------------------------

            var assignment =
                await _context.AssetAssignments
                    .Include(a => a.Asset)
                    .Include(a => a.User)
                    .FirstOrDefaultAsync(a => a.Id == id);


            if (assignment == null)
            {
                return NotFound();
            }


            // -----------------------------------------------------
            // ALREADY RETURNED
            // -----------------------------------------------------

            if (!assignment.IsActive)
            {
                TempData["ErrorMessage"] =
                    "This asset has already been returned.";

                return RedirectToAction(nameof(Index));
            }


            // -----------------------------------------------------
            // CHECK ASSET
            // -----------------------------------------------------

            if (assignment.Asset == null)
            {
                TempData["ErrorMessage"] =
                    "The asset associated with this assignment could not be found.";

                return RedirectToAction(nameof(Index));
            }


            // -----------------------------------------------------
            // SAVE RETURN DATE
            // -----------------------------------------------------

            DateTime returnDate =
                DateTime.Now;


            // -----------------------------------------------------
            // CLOSE ASSIGNMENT
            // -----------------------------------------------------

            assignment.IsActive = false;

            assignment.ReturnDate =
                returnDate;


            // -----------------------------------------------------
            // MAKE ASSET AVAILABLE
            // -----------------------------------------------------

            assignment.Asset.Status =
                "Available";

            assignment.Asset.UpdatedDate =
                returnDate;


            // -----------------------------------------------------
            // SAVE ASSIGNMENT + ASSET
            //
            // Do not create an AssetTransfer here because the
            // AssetTransfer model in this project does not contain
            // the UserId and Reason properties that were previously
            // being assigned.
            // -----------------------------------------------------

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                TempData["ErrorMessage"] =
                    "The asset could not be returned. Please check the assignment information and try again.";

                return RedirectToAction(nameof(Index));
            }


            TempData["SuccessMessage"] =
                "Asset returned successfully.";


            return RedirectToAction(nameof(Index));
        }


        // =========================================================
        // DELETE - GET
        //
        // There is no Assignment.Delete permission in the
        // current permission list.
        //
        // Deletion is restricted to Asset Manager.
        // =========================================================

        [Authorize(Roles = "Asset Manager")]
        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }


            var assignment =
                await _context.AssetAssignments
                    .Include(a => a.Asset)
                    .Include(a => a.User)
                    .FirstOrDefaultAsync(a => a.Id == id);


            if (assignment == null)
            {
                return NotFound();
            }


            return View(assignment);
        }


        // =========================================================
        // DELETE - POST
        // Asset Manager only
        // =========================================================

        [Authorize(Roles = "Asset Manager")]
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
            int id)
        {
            var assignment =
                await _context.AssetAssignments
                    .Include(a => a.Asset)
                    .FirstOrDefaultAsync(a => a.Id == id);


            if (assignment == null)
            {
                return NotFound();
            }


            // -----------------------------------------------------
            // ACTIVE ASSIGNMENTS CANNOT BE DELETED
            // -----------------------------------------------------

            if (assignment.IsActive)
            {
                TempData["ErrorMessage"] =
                    "Active assignments cannot be deleted. " +
                    "Return the asset first.";

                return RedirectToAction(nameof(Index));
            }


            _context.AssetAssignments.Remove(
                assignment);


            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                TempData["ErrorMessage"] =
                    "The assignment history could not be deleted.";

                return RedirectToAction(nameof(Index));
            }


            TempData["SuccessMessage"] =
                "Assignment history deleted successfully.";


            return RedirectToAction(nameof(Index));
        }


        // =========================================================
        // LOAD ASSETS AND USERS
        // =========================================================

        private async Task LoadDropdowns()
        {
            ViewBag.Assets =
                await _context.Assets
                    .Include(a => a.Category)
                    .Where(a => a.Status == "Available")
                    .OrderBy(a => a.AssetCode)
                    .ToListAsync();


            await LoadUsers();
        }


        // =========================================================
        // LOAD ACTIVE USERS
        // =========================================================

        private async Task LoadUsers()
        {
            ViewBag.Users =
                await _context.Users
                    .Include(u => u.Role)
                    .Where(u => u.IsActive)
                    .OrderBy(u => u.FirstName)
                    .ThenBy(u => u.LastName)
                    .ToListAsync();
        }
    }
}