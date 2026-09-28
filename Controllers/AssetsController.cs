using System.Security.Claims;
using InventoryManagementSystem.Authorization;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Data.Services;
using InventoryManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QRCoder;

namespace InventoryManagementSystem.Controllers
{
    public class AssetsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly NotificationService _notificationService;
        private readonly AuditService _auditService;

        public AssetsController(
            ApplicationDbContext context,
            NotificationService notificationService,
            AuditService auditService)
        {
            _context = context;
            _notificationService = notificationService;
            _auditService = auditService;
        }


        // ============================================================
        // INDEX
        // ============================================================

        [PermissionAuthorize("Asset.View")]
        public async Task<IActionResult> Index(
            string? searchString,
            int? categoryId,
            int? organisationId,
            int? departmentId,
            string? status)
        {
            var query = _context.Assets
                .Include(a => a.Category)
                .Include(a => a.Organisation)
                .Include(a => a.Department)
                .AsQueryable();


            // --------------------------------------------------------
            // SEARCH
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                searchString = searchString.Trim();

                query = query.Where(a =>
                    a.AssetCode.Contains(searchString) ||
                    a.Name.Contains(searchString) ||
                    (a.SerialNumber != null &&
                     a.SerialNumber.Contains(searchString)) ||
                    (a.Location != null &&
                     a.Location.Contains(searchString)) ||
                    (a.Vendor != null &&
                     a.Vendor.Contains(searchString)));
            }


            // --------------------------------------------------------
            // CATEGORY FILTER
            // --------------------------------------------------------

            if (categoryId.HasValue)
            {
                query = query.Where(a =>
                    a.CategoryId == categoryId.Value);
            }


            // --------------------------------------------------------
            // ORGANISATION FILTER
            // --------------------------------------------------------

            if (organisationId.HasValue)
            {
                query = query.Where(a =>
                    a.OrganisationId == organisationId.Value);
            }


            // --------------------------------------------------------
            // DEPARTMENT FILTER
            // --------------------------------------------------------

            if (departmentId.HasValue)
            {
                query = query.Where(a =>
                    a.DepartmentId == departmentId.Value);
            }


            // --------------------------------------------------------
            // STATUS FILTER
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(a =>
                    a.Status == status);
            }


            var assets = await query
                .OrderByDescending(a => a.Id)
                .ToListAsync();


            // --------------------------------------------------------
            // CATEGORY DROPDOWN
            // --------------------------------------------------------

            ViewBag.Categories = new SelectList(
                await _context.Categories
                    .OrderBy(c => c.Name)
                    .ToListAsync(),
                "Id",
                "Name",
                categoryId);


            // --------------------------------------------------------
            // ORGANISATION DROPDOWN
            // --------------------------------------------------------

            ViewBag.Organisation = new SelectList(
                await _context.Organisation
                    .OrderBy(o => o.Name)
                    .ToListAsync(),
                "Id",
                "Name",
                organisationId);


            // --------------------------------------------------------
            // DEPARTMENT DROPDOWN
            // --------------------------------------------------------

            ViewBag.Departments = new SelectList(
                await _context.Departments
                    .OrderBy(d => d.Name)
                    .ToListAsync(),
                "Id",
                "Name",
                departmentId);


            ViewBag.SearchString = searchString;
            ViewBag.Status = status;


            return View(assets);
        }


        // ============================================================
        // DETAILS
        // ============================================================

        [PermissionAuthorize("Asset.View")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();


            var asset = await _context.Assets
                .Include(a => a.Category)
                .Include(a => a.Organisation)
                .Include(a => a.Department)
                .FirstOrDefaultAsync(a => a.Id == id);


            if (asset == null)
                return NotFound();


            return View(asset);
        }


        // ============================================================
        // QR CODE
        // ============================================================
        // Generates a QR code for the selected asset.
        //
        // The QR code contains the complete URL of:
        //
        // AssetNexus -> Assets -> Details
        //
        // Permission required:
        // Asset.View
        // ============================================================

        [PermissionAuthorize("Asset.View")]
        [HttpGet]
        public async Task<IActionResult> QrCode(int id)
        {
            var asset = await _context.Assets
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asset == null)
                return NotFound();


            // --------------------------------------------------------
            // CREATE URL TO ASSET DETAILS
            // --------------------------------------------------------

            string? assetDetailsUrl =
                Url.Action(
                    "Details",
                    "Assets",
                    new { id = asset.Id },
                    Request.Scheme);


            if (string.IsNullOrWhiteSpace(assetDetailsUrl))
            {
                return BadRequest(
                    "Unable to create asset details URL.");
            }


            // --------------------------------------------------------
            // CREATE QR CODE
            // --------------------------------------------------------

            using QRCodeGenerator qrGenerator =
                new QRCodeGenerator();


            using QRCodeData qrCodeData =
                qrGenerator.CreateQrCode(
                    assetDetailsUrl,
                    QRCodeGenerator.ECCLevel.Q);


            PngByteQRCode qrCode =
                new PngByteQRCode(qrCodeData);


            byte[] qrCodeImage =
                qrCode.GetGraphic(20);


            // --------------------------------------------------------
            // RETURN PNG IMAGE
            // --------------------------------------------------------

            return File(
                qrCodeImage,
                "image/png");
        }


        // ============================================================
        // QR DISPLAY PAGE
        // ============================================================

        [PermissionAuthorize("Asset.View")]
        [HttpGet]
        public async Task<IActionResult> QR(int id)
        {
            var asset = await _context.Assets
                .Include(a => a.Category)
                .Include(a => a.Organisation)
                .Include(a => a.Department)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asset == null)
                return NotFound();

            return View("QR", asset);
        }


        // ============================================================
        // SCAN QR PAGE
        // ============================================================

        [PermissionAuthorize("Asset.View")]
        [HttpGet]
        public IActionResult ScanQR()
        {
            return View();
        }


        // ============================================================
        // IDENTIFY ASSET USING QR / ASSET CODE
        // ============================================================
        //
        // This endpoint supports two types of QR values:
        //
        // 1. Asset Code
        //    Example:
        //    AST-001
        //
        // 2. Asset Details URL
        //    Example:
        //    https://localhost:xxxx/Assets/Details/1
        //
        // ============================================================

        [PermissionAuthorize("Asset.View")]
        [HttpGet]
        public async Task<IActionResult> IdentifyByQR(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "QR code is empty."
                });
            }


            code = code.Trim();


            Asset? asset = null;


            // --------------------------------------------------------
            // OPTION 1:
            // QR contains Asset Details URL
            // --------------------------------------------------------

            if (Uri.TryCreate(
                    code,
                    UriKind.Absolute,
                    out Uri? qrUri))
            {
                string path =
                    qrUri.AbsolutePath.Trim('/');


                string[] segments =
                    path.Split(
                        '/',
                        StringSplitOptions.RemoveEmptyEntries);


                // Expected:
                //
                // Assets / Details / 5
                //
                if (segments.Length >= 3 &&
                    segments[0].Equals(
                        "Assets",
                        StringComparison.OrdinalIgnoreCase) &&
                    segments[1].Equals(
                        "Details",
                        StringComparison.OrdinalIgnoreCase))
                {
                    string idValue =
                        segments[2];


                    if (int.TryParse(
                            idValue,
                            out int assetId))
                    {
                        asset = await _context.Assets
                            .Include(a => a.Category)
                            .Include(a => a.Organisation)
                            .Include(a => a.Department)
                            .FirstOrDefaultAsync(
                                a => a.Id == assetId);
                    }
                }
            }


            // --------------------------------------------------------
            // OPTION 2:
            // QR contains Asset Code
            // --------------------------------------------------------

            if (asset == null)
            {
                asset = await _context.Assets
                    .Include(a => a.Category)
                    .Include(a => a.Organisation)
                    .Include(a => a.Department)
                    .FirstOrDefaultAsync(
                        a => a.AssetCode == code);
            }


            // --------------------------------------------------------
            // ASSET NOT FOUND
            // --------------------------------------------------------

            if (asset == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Asset not found."
                });
            }


            // --------------------------------------------------------
            // RETURN ASSET INFORMATION
            // --------------------------------------------------------

            return Json(new
            {
                success = true,

                id = asset.Id,

                assetCode = asset.AssetCode,

                name = asset.Name,

                description = asset.Description,

                serialNumber = asset.SerialNumber,

                purchaseDate = asset.PurchaseDate,

                purchaseCost = asset.PurchaseCost,

                location = asset.Location,

                vendor = asset.Vendor,

                status = asset.Status,

                category =
                    asset.Category != null
                        ? asset.Category.Name
                        : "",

                organisation =
                    asset.Organisation != null
                        ? asset.Organisation.Name
                        : "",

                department =
                    asset.Department != null
                        ? asset.Department.Name
                        : ""
            });
        }


        // ============================================================
        // CREATE - GET
        // ============================================================

        [PermissionAuthorize("Asset.Create")]
        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();

            return View();
        }


        // ============================================================
        // CREATE - POST
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("Asset.Create")]
        public async Task<IActionResult> Create(
            [Bind(
                "Id,AssetCode,Name,CategoryId,Description,SerialNumber," +
                "PurchaseDate,PurchaseCost,Location,DepartmentId," +
                "OrganisationId,Vendor,Status")]
            Asset asset)
        {
            // --------------------------------------------------------
            // CHECK DUPLICATE ASSET CODE
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(asset.AssetCode))
            {
                asset.AssetCode =
                    asset.AssetCode.Trim();


                bool assetCodeExists =
                    await _context.Assets.AnyAsync(a =>
                        a.AssetCode == asset.AssetCode);


                if (assetCodeExists)
                {
                    ModelState.AddModelError(
                        "AssetCode",
                        "An asset with this Asset Code already exists.");
                }
            }


            // --------------------------------------------------------
            // CHECK CATEGORY
            // --------------------------------------------------------

            if (asset.CategoryId > 0)
            {
                bool categoryExists =
                    await _context.Categories.AnyAsync(c =>
                        c.Id == asset.CategoryId);


                if (!categoryExists)
                {
                    ModelState.AddModelError(
                        "CategoryId",
                        "Selected category does not exist.");
                }
            }


            // --------------------------------------------------------
            // CHECK ORGANISATION
            // --------------------------------------------------------

            if (asset.OrganisationId.HasValue)
            {
                bool organisationExists =
                    await _context.Organisation.AnyAsync(o =>
                        o.Id == asset.OrganisationId.Value);


                if (!organisationExists)
                {
                    ModelState.AddModelError(
                        "OrganisationId",
                        "Selected organisation does not exist.");
                }
            }


            // --------------------------------------------------------
            // CHECK DEPARTMENT
            // --------------------------------------------------------

            if (asset.DepartmentId.HasValue)
            {
                bool departmentExists =
                    await _context.Departments.AnyAsync(d =>
                        d.Id == asset.DepartmentId.Value);


                if (!departmentExists)
                {
                    ModelState.AddModelError(
                        "DepartmentId",
                        "Selected department does not exist.");
                }
            }


            // --------------------------------------------------------
            // SAVE ASSET
            // --------------------------------------------------------

            if (ModelState.IsValid)
            {
                if (string.IsNullOrWhiteSpace(asset.Status))
                {
                    asset.Status = "Available";
                }


                asset.CreatedDate =
                    DateTime.Now;


                _context.Assets.Add(asset);

                await _context.SaveChangesAsync();


                // ----------------------------------------------------
                // CREATE NOTIFICATION
                // ----------------------------------------------------

                await NotifyAssetChange(
                    "Created",
                    asset);


                // ----------------------------------------------------
                // CREATE AUDIT LOG
                // ----------------------------------------------------

                int? currentUserId =
                    GetCurrentUserId();

                // Always create an audit record after a successful asset creation.
                // UserId is nullable in AuditLog, so the audit entry is still
                // recorded even if the current user claim is unavailable.
                await _auditService.LogAsync(
                    "Created",
                    "Asset",
                    asset.Id,
                    currentUserId,
                    $"Asset '{asset.Name}' ({asset.AssetCode}) was created."
                );


                TempData["SuccessMessage"] =
                    "Asset created successfully.";


                return RedirectToAction(
                    nameof(Index));
            }


            // --------------------------------------------------------
            // INVALID MODEL
            // --------------------------------------------------------

            await LoadDropdowns(
                asset.CategoryId,
                asset.OrganisationId,
                asset.DepartmentId);


            return View(asset);
        }


        // ============================================================
        // EDIT - GET
        // ============================================================

        [PermissionAuthorize("Asset.Edit")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();


            var asset =
                await _context.Assets
                    .FirstOrDefaultAsync(
                        a => a.Id == id);


            if (asset == null)
                return NotFound();


            await LoadDropdowns(
                asset.CategoryId,
                asset.OrganisationId,
                asset.DepartmentId);


            return View(asset);
        }


        // ============================================================
        // EDIT - POST
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("Asset.Edit")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind(
                "Id,AssetCode,Name,CategoryId,Description,SerialNumber," +
                "PurchaseDate,PurchaseCost,Location,DepartmentId," +
                "OrganisationId,Vendor,Status")]
            Asset asset)
        {
            if (id != asset.Id)
                return NotFound();


            // --------------------------------------------------------
            // CHECK DUPLICATE ASSET CODE
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(asset.AssetCode))
            {
                asset.AssetCode =
                    asset.AssetCode.Trim();


                bool duplicateAssetCode =
                    await _context.Assets.AnyAsync(a =>
                        a.AssetCode == asset.AssetCode &&
                        a.Id != asset.Id);


                if (duplicateAssetCode)
                {
                    ModelState.AddModelError(
                        "AssetCode",
                        "Another asset already uses this Asset Code.");
                }
            }


            // --------------------------------------------------------
            // SAVE CHANGES
            // --------------------------------------------------------

            if (ModelState.IsValid)
            {
                try
                {
                    var existingAsset =
                        await _context.Assets
                            .FirstOrDefaultAsync(
                                a => a.Id == id);


                    if (existingAsset == null)
                        return NotFound();


                    existingAsset.AssetCode =
                        asset.AssetCode;

                    existingAsset.Name =
                        asset.Name;

                    existingAsset.CategoryId =
                        asset.CategoryId;

                    existingAsset.Description =
                        asset.Description;

                    existingAsset.SerialNumber =
                        asset.SerialNumber;

                    existingAsset.PurchaseDate =
                        asset.PurchaseDate;

                    existingAsset.PurchaseCost =
                        asset.PurchaseCost;

                    existingAsset.Location =
                        asset.Location;

                    existingAsset.DepartmentId =
                        asset.DepartmentId;

                    existingAsset.OrganisationId =
                        asset.OrganisationId;

                    existingAsset.Vendor =
                        asset.Vendor;

                    existingAsset.Status =
                        asset.Status;

                    existingAsset.UpdatedDate =
                        DateTime.Now;


                    await _context.SaveChangesAsync();


                    // ------------------------------------------------
                    // CREATE NOTIFICATION
                    // ------------------------------------------------

                    await NotifyAssetChange(
                        "Updated",
                        existingAsset);


                    // ------------------------------------------------
                    // CREATE AUDIT LOG
                    // ------------------------------------------------

                    int? currentUserId =
                        GetCurrentUserId();

                    // Always create an audit record after a successful asset update.
                    await _auditService.LogAsync(
                        "Updated",
                        "Asset",
                        existingAsset.Id,
                        currentUserId,
                        $"Asset '{existingAsset.Name}' ({existingAsset.AssetCode}) was updated."
                    );


                    TempData["SuccessMessage"] =
                        "Asset updated successfully.";


                    return RedirectToAction(
                        nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!AssetExists(asset.Id))
                        return NotFound();

                    throw;
                }
            }


            // --------------------------------------------------------
            // INVALID MODEL
            // --------------------------------------------------------

            await LoadDropdowns(
                asset.CategoryId,
                asset.OrganisationId,
                asset.DepartmentId);


            return View(asset);
        }


        // ============================================================
        // DELETE - GET
        // ============================================================

        [PermissionAuthorize("Asset.Delete")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();


            var asset =
                await _context.Assets
                    .Include(a => a.Category)
                    .Include(a => a.Organisation)
                    .Include(a => a.Department)
                    .FirstOrDefaultAsync(
                        a => a.Id == id);


            if (asset == null)
                return NotFound();


            return View(asset);
        }


        // ============================================================
        // DELETE - POST
        // ============================================================

        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("Asset.Delete")]
        public async Task<IActionResult> DeleteConfirmed(
            int id)
        {
            var asset =
                await _context.Assets
                    .FirstOrDefaultAsync(
                        a => a.Id == id);


            if (asset == null)
            {
                TempData["ErrorMessage"] =
                    "Asset not found.";

                return RedirectToAction(
                    nameof(Index));
            }


            // --------------------------------------------------------
            // DO NOT DELETE ASSIGNED ASSET
            // --------------------------------------------------------

            if (asset.Status == "Assigned")
            {
                TempData["ErrorMessage"] =
                    "Assigned assets cannot be deleted. " +
                    "Return the asset before deleting it.";

                return RedirectToAction(
                    nameof(Index));
            }


            // --------------------------------------------------------
            // CHECK ACTIVE ASSIGNMENT
            // --------------------------------------------------------

            bool hasActiveAssignment =
                await _context.AssetAssignments
                    .AnyAsync(a =>
                        a.AssetId == id &&
                        a.IsActive);


            if (hasActiveAssignment)
            {
                TempData["ErrorMessage"] =
                    "This asset has an active assignment " +
                    "and cannot be deleted.";

                return RedirectToAction(
                    nameof(Index));
            }


            // --------------------------------------------------------
            // STORE DETAILS BEFORE DELETE
            // --------------------------------------------------------

            string assetName =
                asset.Name;

            string assetCode =
                asset.AssetCode;


            // --------------------------------------------------------
            // DELETE
            // --------------------------------------------------------

            _context.Assets.Remove(asset);

            await _context.SaveChangesAsync();


            // --------------------------------------------------------
            // NOTIFICATION + AUDIT
            // --------------------------------------------------------

            int? currentUserId =
                GetCurrentUserId();

            // Notification is only sent when a valid user is available.
            if (currentUserId.HasValue)
            {
                await _notificationService.NotifyAssetChangeAsync(
                    "Deleted",
                    id,
                    assetName,
                    assetCode,
                    currentUserId.Value);
            }

            // Always create an audit record after a successful asset deletion.
            // The audit model allows UserId to be null.
            await _auditService.LogAsync(
                "Deleted",
                "Asset",
                id,
                currentUserId,
                $"Asset '{assetName}' ({assetCode}) was deleted."
            );


            TempData["SuccessMessage"] =
                $"Asset '{assetCode}' deleted successfully.";


            return RedirectToAction(
                nameof(Index));
        }


        // ============================================================
        // NOTIFICATION HELPER
        // ============================================================

        private async Task NotifyAssetChange(
            string action,
            Asset asset)
        {
            int? currentUserId =
                GetCurrentUserId();


            if (!currentUserId.HasValue)
                return;


            await _notificationService.NotifyAssetChangeAsync(
                action,
                asset.Id,
                asset.Name,
                asset.AssetCode,
                currentUserId.Value);
        }


        // ============================================================
        // GET CURRENT USER ID
        // ============================================================

        private int? GetCurrentUserId()
        {
            // Primary source: database User.Id stored in NameIdentifier during login.
            var userIdClaim =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (int.TryParse(userIdClaim, out int userId) && userId > 0)
            {
                // Make sure the ID actually exists before using it as the FK.
                bool userExists = _context.Users.Any(u => u.Id == userId);

                if (userExists)
                {
                    return userId;
                }
            }

            // Fallback: resolve the logged-in user by email.
            var email =
                User.FindFirstValue(ClaimTypes.Email);

            if (!string.IsNullOrWhiteSpace(email))
            {
                var userByEmail = _context.Users
                    .FirstOrDefault(u => u.Email == email);

                if (userByEmail != null)
                {
                    return userByEmail.Id;
                }
            }

            // Fallback: resolve the logged-in user by username/name.
            var username =
                User.FindFirstValue("Username") ??
                User.Identity?.Name;

            if (!string.IsNullOrWhiteSpace(username))
            {
                var userByUsername = _context.Users
                    .FirstOrDefault(u => u.Username == username);

                if (userByUsername != null)
                {
                    return userByUsername.Id;
                }
            }

            // AuditLog.UserId is nullable, so CRUD audit logging can still
            // continue even if no matching logged-in user can be resolved.
            return null;
        }


        // ============================================================
        // LOAD DROPDOWNS
        // ============================================================

        private async Task LoadDropdowns(
            int? selectedCategory = null,
            int? selectedOrganisation = null,
            int? selectedDepartment = null)
        {
            // --------------------------------------------------------
            // CATEGORIES
            // --------------------------------------------------------

            ViewBag.Categories =
                new SelectList(
                    await _context.Categories
                        .OrderBy(c => c.Name)
                        .ToListAsync(),
                    "Id",
                    "Name",
                    selectedCategory);


            // --------------------------------------------------------
            // ORGANISATION
            // --------------------------------------------------------

            ViewBag.Organisation =
                new SelectList(
                    await _context.Organisation
                        .OrderBy(o => o.Name)
                        .ToListAsync(),
                    "Id",
                    "Name",
                    selectedOrganisation);


            // --------------------------------------------------------
            // DEPARTMENTS
            // --------------------------------------------------------

            ViewBag.Departments =
                new SelectList(
                    await _context.Departments
                        .OrderBy(d => d.Name)
                        .ToListAsync(),
                    "Id",
                    "Name",
                    selectedDepartment);
        }


        // ============================================================
        // CHECK ASSET EXISTS
        // ============================================================

        private bool AssetExists(int id)
        {
            return _context.Assets
                .Any(e => e.Id == id);
        }
    }
}