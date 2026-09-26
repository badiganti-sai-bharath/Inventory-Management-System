using System.Security.Claims;
using InventoryManagementSystem.Authorization;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Controllers
{
    public class AssetTransfersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AssetTransfersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // INDEX
        // Permission: Transfer.View
        // =========================================================
        [PermissionAuthorize("Transfer.View")]
        public async Task<IActionResult> Index(string? search)
        {
            var query = _context.AssetTransfers
                .Include(t => t.Asset)
                    .ThenInclude(a => a!.Category)
                .Include(t => t.FromUser)
                    .ThenInclude(u => u!.Role)
                .Include(t => t.ToUser)
                    .ThenInclude(u => u!.Role)
                .Include(t => t.TransferredByUser)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(t =>
                    (t.Asset != null &&
                     (t.Asset.AssetCode.Contains(search) ||
                      t.Asset.Name.Contains(search))) ||

                    (t.FromUser != null &&
                     (t.FromUser.FirstName + " " +
                      t.FromUser.LastName).Contains(search)) ||

                    (t.ToUser != null &&
                     (t.ToUser.FirstName + " " +
                      t.ToUser.LastName).Contains(search))
                );
            }

            var transfers = await query
                .OrderByDescending(t => t.TransferDate)
                .ToListAsync();

            ViewBag.Search = search;

            return View(transfers);
        }

        // =========================================================
        // DETAILS
        // Permission: Transfer.View
        // =========================================================
        [PermissionAuthorize("Transfer.View")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var transfer = await _context.AssetTransfers
                .Include(t => t.Asset)
                    .ThenInclude(a => a!.Category)
                .Include(t => t.Asset)
                    .ThenInclude(a => a!.Organisation)
                .Include(t => t.Asset)
                    .ThenInclude(a => a!.Department)
                .Include(t => t.FromUser)
                    .ThenInclude(u => u!.Role)
                .Include(t => t.ToUser)
                    .ThenInclude(u => u!.Role)
                .Include(t => t.TransferredByUser)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (transfer == null)
                return NotFound();

            return View(transfer);
        }

        // =========================================================
        // CREATE - GET
        // Permission: Transfer.Create
        // =========================================================
        [PermissionAuthorize("Transfer.Create")]
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();

            return View(new AssetTransfer());
        }

        // =========================================================
        // CREATE - POST
        // Permission: Transfer.Create
        // =========================================================
        [PermissionAuthorize("Transfer.Create")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AssetTransfer transfer)
        {
            // Remove navigation-property validation errors
            ModelState.Remove("Asset");
            ModelState.Remove("FromUser");
            ModelState.Remove("ToUser");
            ModelState.Remove("TransferredByUser");

            if (!ModelState.IsValid)
            {
                await LoadDropdowns(transfer);
                return View(transfer);
            }

            // Source and destination cannot be same
            if (transfer.FromUserId == transfer.ToUserId)
            {
                ModelState.AddModelError(
                    "ToUserId",
                    "The source and destination users must be different."
                );

                await LoadDropdowns(transfer);
                return View(transfer);
            }

            // Find asset
            var asset = await _context.Assets
                .Include(a => a.Assignments)
                .FirstOrDefaultAsync(a => a.Id == transfer.AssetId);

            if (asset == null)
            {
                ModelState.AddModelError(
                    "AssetId",
                    "Selected asset was not found."
                );

                await LoadDropdowns(transfer);
                return View(transfer);
            }

            // Find current active assignment
            var currentAssignment = await _context.AssetAssignments
                .FirstOrDefaultAsync(a =>
                    a.AssetId == transfer.AssetId &&
                    a.IsActive);

            if (currentAssignment == null)
            {
                ModelState.AddModelError(
                    "AssetId",
                    "This asset is not currently assigned to any user."
                );

                await LoadDropdowns(transfer);
                return View(transfer);
            }

            // Make sure From User is current holder
            if (currentAssignment.UserId != transfer.FromUserId)
            {
                ModelState.AddModelError(
                    "FromUserId",
                    "The selected source user is not the current holder of this asset."
                );

                await LoadDropdowns(transfer);
                return View(transfer);
            }

            // Validate destination user
            var destinationUser = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.Id == transfer.ToUserId &&
                    u.IsActive);

            if (destinationUser == null)
            {
                ModelState.AddModelError(
                    "ToUserId",
                    "The selected destination user is not active."
                );

                await LoadDropdowns(transfer);
                return View(transfer);
            }

            // Get logged-in user
            var currentUserIdString =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(
                    currentUserIdString,
                    out int transferredByUserId))
            {
                return Forbid();
            }

            // =====================================================
            // CLOSE OLD ASSIGNMENT
            // =====================================================

            currentAssignment.IsActive = false;
            currentAssignment.ReturnDate = DateTime.Now;

            // =====================================================
            // CREATE NEW ASSIGNMENT
            // =====================================================

            var newAssignment = new AssetAssignment
            {
                AssetId = transfer.AssetId,
                UserId = transfer.ToUserId,
                AssignmentDate = DateTime.Now,

                Remarks =
                    $"Transferred from " +
                    $"{currentAssignment.User?.FirstName} " +
                    $"{currentAssignment.User?.LastName}. " +
                    $"{transfer.Remarks}",

                IsActive = true
            };

            // =====================================================
            // CREATE TRANSFER HISTORY
            // =====================================================

            transfer.TransferredByUserId = transferredByUserId;
            transfer.TransferDate = DateTime.Now;

            _context.AssetAssignments.Add(newAssignment);
            _context.AssetTransfers.Add(transfer);

            // Asset remains assigned
            asset.Status = "Assigned";
            asset.UpdatedDate = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Asset transferred successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =========================================================
        // DELETE - GET
        // Permission: Transfer.Delete
        // =========================================================
        [PermissionAuthorize("Transfer.Delete")]
        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var transfer = await _context.AssetTransfers
                .Include(t => t.Asset)
                .Include(t => t.FromUser)
                .Include(t => t.ToUser)
                .Include(t => t.TransferredByUser)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (transfer == null)
                return NotFound();

            return View(transfer);
        }

        // =========================================================
        // DELETE - POST
        // Permission: Transfer.Delete
        // =========================================================
        [PermissionAuthorize("Transfer.Delete")]
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var transfer = await _context.AssetTransfers
                .FirstOrDefaultAsync(t => t.Id == id);

            if (transfer == null)
                return NotFound();

            _context.AssetTransfers.Remove(transfer);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Transfer history deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =========================================================
        // LOAD DROPDOWNS
        // =========================================================
        private async Task LoadDropdowns(
            AssetTransfer? transfer = null)
        {
            // Only assets that currently have
            // an active assignment
            var assets = await _context.Assets
                .Where(a =>
                    a.Assignments.Any(
                        assignment =>
                            assignment.IsActive))
                .Include(a => a.Category)
                .OrderBy(a => a.Name)
                .ToListAsync();

            ViewBag.Assets = assets;

            // Only active users
            var users = await _context.Users
                .Where(u => u.IsActive)
                .Include(u => u.Role)
                .OrderBy(u => u.FirstName)
                .ThenBy(u => u.LastName)
                .ToListAsync();

            ViewBag.Users = users;
        }
    }
}