using InventoryManagementSystem.Authorization;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Controllers
{
    public class MaintenanceController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MaintenanceController(ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // INDEX
        // Permission: Maintenance.View
        // =========================================================
        [PermissionAuthorize("Maintenance.View")]
        public async Task<IActionResult> Index(
            string? search,
            string? status)
        {
            var query = _context.MaintenanceRecords
                .Include(m => m.Asset)
                    .ThenInclude(a => a!.Category)
                .AsQueryable();

            // Search
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(m =>
                    (m.Asset != null &&
                     (m.Asset.AssetCode.Contains(search) ||
                      m.Asset.Name.Contains(search))) ||

                    (!string.IsNullOrEmpty(m.MaintenanceType) &&
                     m.MaintenanceType.Contains(search)) ||

                    (!string.IsNullOrEmpty(m.Technician) &&
                     m.Technician.Contains(search)));
            }

            // Status filter
            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(m => m.Status == status);
            }

            var records = await query
                .OrderByDescending(m => m.ScheduledDate)
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.Status = status;

            return View(records);
        }


        // =========================================================
        // DETAILS
        // Permission: Maintenance.View
        // =========================================================
        [PermissionAuthorize("Maintenance.View")]
        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var maintenance = await _context.MaintenanceRecords
                .Include(m => m.Asset)
                    .ThenInclude(a => a!.Category)

                .Include(m => m.Asset)
                    .ThenInclude(a => a!.Organisation)

                .Include(m => m.Asset)
                    .ThenInclude(a => a!.Department)

                .FirstOrDefaultAsync(m => m.Id == id);

            if (maintenance == null)
            {
                return NotFound();
            }

            return View(maintenance);
        }


        // =========================================================
        // CREATE - GET
        // Permission: Maintenance.Create
        // =========================================================
        [PermissionAuthorize("Maintenance.Create")]
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadAssets();

            return View(new Maintenance
            {
                ScheduledDate = DateTime.Now.AddDays(1),
                Status = "Scheduled"
            });
        }


        // =========================================================
        // CREATE - POST
        // Permission: Maintenance.Create
        // =========================================================
        [PermissionAuthorize("Maintenance.Create")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Maintenance maintenance)
        {
            // Navigation property is loaded by EF,
            // not supplied by the form.
            ModelState.Remove("Asset");

            if (!ModelState.IsValid)
            {
                await LoadAssets();
                return View(maintenance);
            }

            // Validate selected asset
            var asset = await _context.Assets
                .FirstOrDefaultAsync(a => a.Id == maintenance.AssetId);

            if (asset == null)
            {
                ModelState.AddModelError(
                    "AssetId",
                    "Selected asset was not found.");

                await LoadAssets();
                return View(maintenance);
            }

            // Prevent maintenance for retired/lost assets
            if (asset.Status == "Retired")
            {
                ModelState.AddModelError(
                    "AssetId",
                    "Maintenance cannot be scheduled for a retired asset.");

                await LoadAssets();
                return View(maintenance);
            }

            if (asset.Status == "Lost")
            {
                ModelState.AddModelError(
                    "AssetId",
                    "Maintenance cannot be scheduled for a lost asset.");

                await LoadAssets();
                return View(maintenance);
            }

            // Set system-managed values
            maintenance.Status = "Scheduled";
            maintenance.CreatedDate = DateTime.Now;
            maintenance.StartDate = null;
            maintenance.CompletionDate = null;

            _context.MaintenanceRecords.Add(maintenance);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Maintenance scheduled successfully.";

            return RedirectToAction(nameof(Index));
        }


        // =========================================================
        // EDIT - GET
        // Permission: Maintenance.Edit
        // =========================================================
        [PermissionAuthorize("Maintenance.Edit")]
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var maintenance = await _context.MaintenanceRecords
                .FirstOrDefaultAsync(m => m.Id == id);

            if (maintenance == null)
            {
                return NotFound();
            }

            await LoadAssets();

            return View(maintenance);
        }


        // =========================================================
        // EDIT - POST
        // Permission: Maintenance.Edit
        // =========================================================
        [PermissionAuthorize("Maintenance.Edit")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            Maintenance maintenance)
        {
            if (id != maintenance.Id)
            {
                return NotFound();
            }

            ModelState.Remove("Asset");

            if (!ModelState.IsValid)
            {
                await LoadAssets();
                return View(maintenance);
            }

            var existing = await _context.MaintenanceRecords
                .FirstOrDefaultAsync(m => m.Id == id);

            if (existing == null)
            {
                return NotFound();
            }

            // Validate selected asset
            var asset = await _context.Assets
                .FirstOrDefaultAsync(a => a.Id == maintenance.AssetId);

            if (asset == null)
            {
                ModelState.AddModelError(
                    "AssetId",
                    "Selected asset was not found.");

                await LoadAssets();
                return View(maintenance);
            }

            // Prevent assigning maintenance to retired/lost asset
            if (asset.Status == "Retired" &&
                existing.AssetId != maintenance.AssetId)
            {
                ModelState.AddModelError(
                    "AssetId",
                    "A retired asset cannot be selected.");

                await LoadAssets();
                return View(maintenance);
            }

            if (asset.Status == "Lost" &&
                existing.AssetId != maintenance.AssetId)
            {
                ModelState.AddModelError(
                    "AssetId",
                    "A lost asset cannot be selected.");

                await LoadAssets();
                return View(maintenance);
            }

            existing.AssetId =
                maintenance.AssetId;

            existing.MaintenanceType =
                maintenance.MaintenanceType;

            existing.ScheduledDate =
                maintenance.ScheduledDate;

            existing.StartDate =
                maintenance.StartDate;

            existing.CompletionDate =
                maintenance.CompletionDate;

            existing.Status =
                maintenance.Status;

            existing.Technician =
                maintenance.Technician;

            existing.Description =
                maintenance.Description;

            existing.Remarks =
                maintenance.Remarks;

            existing.Cost =
                maintenance.Cost;

            existing.UpdatedDate =
                DateTime.Now;

            // Keep asset status synchronized
            if (existing.Status == "In Progress")
            {
                asset.Status = "Under Maintenance";
                asset.UpdatedDate = DateTime.Now;
            }
            else if (existing.Status == "Completed" ||
                     existing.Status == "Cancelled")
            {
                if (asset.Status == "Under Maintenance")
                {
                    asset.Status = "Available";
                    asset.UpdatedDate = DateTime.Now;
                }
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Maintenance record updated successfully.";

            return RedirectToAction(nameof(Index));
        }


        // =========================================================
        // START
        // Permission: Maintenance.Edit
        // =========================================================
        [PermissionAuthorize("Maintenance.Edit")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Start(int id)
        {
            var maintenance = await _context.MaintenanceRecords
                .Include(m => m.Asset)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (maintenance == null)
            {
                return NotFound();
            }

            // Only Scheduled maintenance can be started
            if (maintenance.Status != "Scheduled")
            {
                TempData["ErrorMessage"] =
                    "Only scheduled maintenance can be started.";

                return RedirectToAction(nameof(Index));
            }

            maintenance.Status = "In Progress";
            maintenance.StartDate = DateTime.Now;
            maintenance.UpdatedDate = DateTime.Now;

            if (maintenance.Asset != null)
            {
                maintenance.Asset.Status =
                    "Under Maintenance";

                maintenance.Asset.UpdatedDate =
                    DateTime.Now;
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Maintenance started successfully.";

            return RedirectToAction(nameof(Index));
        }


        // =========================================================
        // COMPLETE
        // Permission: Maintenance.Edit
        // =========================================================
        [PermissionAuthorize("Maintenance.Edit")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id)
        {
            var maintenance = await _context.MaintenanceRecords
                .Include(m => m.Asset)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (maintenance == null)
            {
                return NotFound();
            }

            // Only In Progress maintenance can be completed
            if (maintenance.Status != "In Progress")
            {
                TempData["ErrorMessage"] =
                    "Only maintenance that is in progress can be completed.";

                return RedirectToAction(nameof(Index));
            }

            maintenance.Status = "Completed";

            maintenance.CompletionDate =
                DateTime.Now;

            maintenance.UpdatedDate =
                DateTime.Now;

            if (maintenance.Asset != null)
            {
                maintenance.Asset.Status =
                    "Available";

                maintenance.Asset.UpdatedDate =
                    DateTime.Now;
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Maintenance completed successfully.";

            return RedirectToAction(nameof(Index));
        }


        // =========================================================
        // CANCEL
        // Permission: Maintenance.Edit
        // =========================================================
        [PermissionAuthorize("Maintenance.Edit")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var maintenance = await _context.MaintenanceRecords
                .Include(m => m.Asset)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (maintenance == null)
            {
                return NotFound();
            }

            // Completed maintenance cannot be cancelled
            if (maintenance.Status == "Completed")
            {
                TempData["ErrorMessage"] =
                    "Completed maintenance cannot be cancelled.";

                return RedirectToAction(nameof(Index));
            }

            // Already cancelled
            if (maintenance.Status == "Cancelled")
            {
                TempData["ErrorMessage"] =
                    "This maintenance is already cancelled.";

                return RedirectToAction(nameof(Index));
            }

            maintenance.Status =
                "Cancelled";

            maintenance.UpdatedDate =
                DateTime.Now;

            if (maintenance.Asset != null &&
                maintenance.Asset.Status == "Under Maintenance")
            {
                maintenance.Asset.Status =
                    "Available";

                maintenance.Asset.UpdatedDate =
                    DateTime.Now;
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Maintenance cancelled successfully.";

            return RedirectToAction(nameof(Index));
        }


        // =========================================================
        // DELETE - GET
        // Permission: Maintenance.Delete
        // =========================================================
        [PermissionAuthorize("Maintenance.Delete")]
        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var maintenance = await _context.MaintenanceRecords
                .Include(m => m.Asset)
                    .ThenInclude(a => a!.Category)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (maintenance == null)
            {
                return NotFound();
            }

            return View(maintenance);
        }


        // =========================================================
        // DELETE - POST
        // Permission: Maintenance.Delete
        // =========================================================
        [PermissionAuthorize("Maintenance.Delete")]
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var maintenance = await _context.MaintenanceRecords
                .FirstOrDefaultAsync(m => m.Id == id);

            if (maintenance == null)
            {
                return NotFound();
            }

            // Prevent deleting active maintenance
            if (maintenance.Status == "In Progress")
            {
                TempData["ErrorMessage"] =
                    "Maintenance that is currently in progress cannot be deleted.";

                return RedirectToAction(nameof(Index));
            }

            _context.MaintenanceRecords.Remove(
                maintenance);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Maintenance record deleted successfully.";

            return RedirectToAction(nameof(Index));
        }


        // =========================================================
        // LOAD ASSETS
        // =========================================================
        private async Task LoadAssets()
        {
            ViewBag.Assets =
                await _context.Assets
                    .Include(a => a.Category)
                    .OrderBy(a => a.Name)
                    .ToListAsync();
        }
    }
}