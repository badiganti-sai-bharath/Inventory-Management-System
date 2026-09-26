using System.Security.Claims;
using InventoryManagementSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(
            ApplicationDbContext context)
        {
            _context = context;
        }


        // =====================================================
        // MAIN DASHBOARD
        // =====================================================

        [HttpGet]
        public IActionResult Index()
        {
            string? accountType =
                User.FindFirstValue("AccountType");

            // -------------------------------------------------
            // ASSET MANAGER
            // -------------------------------------------------

            if (accountType == "AssetManager")
            {
                return RedirectToAction(
                    nameof(AssetManager));
            }

            // -------------------------------------------------
            // INVENTORY EXECUTIVE
            // -------------------------------------------------

            if (accountType == "InventoryExecutive")
            {
                return RedirectToAction(
                    nameof(InventoryExecutive));
            }

            // -------------------------------------------------
            // NORMAL USER
            // -------------------------------------------------

            return RedirectToAction(
                nameof(UserDashboard));
        }


        // =====================================================
        // ACCESS INFORMATION
        // =====================================================
        //
        // This action is required for:
        //
        // /Dashboard/AccessInformation
        //
        // It displays information about the current user's
        // account type and available access.
        // =====================================================

        [HttpGet]
        public IActionResult AccessInformation()
        {
            string? accountType =
                User.FindFirstValue("AccountType");

            ViewBag.AccountType =
                string.IsNullOrWhiteSpace(accountType)
                    ? "User"
                    : accountType;

            ViewBag.UserName =
                User.Identity?.Name ?? "User";

            ViewBag.IsAuthenticated =
                User.Identity?.IsAuthenticated ?? false;

            return View();
        }


        // =====================================================
        // ASSET MANAGER DASHBOARD
        // =====================================================

        [HttpGet]
        public async Task<IActionResult> AssetManager()
        {
            string? accountType =
                User.FindFirstValue("AccountType");

            if (accountType != "AssetManager")
            {
                return Forbid();
            }

            // -------------------------------------------------
            // COMMON DASHBOARD DATA
            // -------------------------------------------------

            await LoadDashboardData();

            // -------------------------------------------------
            // INVENTORY EXECUTIVE COUNT
            // -------------------------------------------------

            ViewBag.InventoryExecutiveCount =
                await _context.InventoryManagers
                    .CountAsync(im =>
                        im.IsActive &&
                        im.User != null &&
                        im.User.IsActive);

            // -------------------------------------------------
            // TOTAL ACTIVE USERS
            // -------------------------------------------------

            ViewBag.TotalUsers =
                await _context.Users
                    .CountAsync(u =>
                        u.IsActive);

            return View();
        }


        // =====================================================
        // INVENTORY EXECUTIVE DASHBOARD
        // =====================================================

        [HttpGet]
        public async Task<IActionResult> InventoryExecutive()
        {
            string? accountType =
                User.FindFirstValue("AccountType");

            if (accountType != "InventoryExecutive")
            {
                return Forbid();
            }

            // -------------------------------------------------
            // COMMON DASHBOARD DATA
            // -------------------------------------------------

            await LoadDashboardData();

            return View();
        }


        // =====================================================
        // NORMAL USER DASHBOARD
        // =====================================================

        [HttpGet]
        public async Task<IActionResult> UserDashboard()
        {
            string? accountType =
                User.FindFirstValue("AccountType");

            if (accountType != "User")
            {
                return Forbid();
            }

            // -------------------------------------------------
            // COMMON DASHBOARD DATA
            // -------------------------------------------------

            await LoadDashboardData();

            // -------------------------------------------------
            // LOAD ASSETS FOR NORMAL USER
            // -------------------------------------------------

            ViewBag.UserDashboardAssets =
                await _context.Assets
                    .Include(a => a.Category)
                    .Include(a => a.Department)
                    .OrderByDescending(a => a.Id)
                    .ToListAsync();

            // -------------------------------------------------
            // RETURN USER DASHBOARD VIEW
            // -------------------------------------------------

            return View("User");
        }


        // =====================================================
        // LOAD COMMON DASHBOARD DATA
        // =====================================================

        private async Task LoadDashboardData()
        {
            // =================================================
            // TOTAL ASSETS
            // =================================================

            ViewBag.TotalAssets =
                await _context.Assets
                    .CountAsync();


            // =================================================
            // AVAILABLE ASSETS
            // =================================================

            ViewBag.AvailableAssets =
                await _context.Assets
                    .CountAsync(a =>
                        a.Status == "Available");


            // =================================================
            // ASSIGNED ASSETS
            // =================================================

            ViewBag.AssignedAssets =
                await _context.Assets
                    .CountAsync(a =>
                        a.Status == "Assigned");


            // =================================================
            // UNDER MAINTENANCE ASSETS
            // =================================================

            ViewBag.MaintenanceAssets =
                await _context.Assets
                    .CountAsync(a =>
                        a.Status == "Under Maintenance");


            // =================================================
            // RETIRED ASSETS
            // =================================================

            ViewBag.RetiredAssets =
                await _context.Assets
                    .CountAsync(a =>
                        a.Status == "Retired");


            // =================================================
            // TOTAL USERS
            // =================================================

            ViewBag.TotalUsers =
                await _context.Users
                    .CountAsync();


            // =================================================
            // ACTIVE USERS
            // =================================================

            ViewBag.ActiveUsers =
                await _context.Users
                    .CountAsync(u =>
                        u.IsActive);


            // =================================================
            // TOTAL CATEGORIES
            // =================================================

            ViewBag.TotalCategories =
                await _context.Categories
                    .CountAsync();


            // =================================================
            // CURRENT LOGGED-IN USER ID
            // =================================================

            int currentUserId = 0;

            string? userIdClaim =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (!string.IsNullOrWhiteSpace(userIdClaim))
            {
                int.TryParse(
                    userIdClaim,
                    out currentUserId);
            }


            // =================================================
            // UNREAD NOTIFICATIONS
            // =================================================

            if (currentUserId > 0)
            {
                ViewBag.UnreadNotifications =
                    await _context.Notifications
                        .CountAsync(n =>
                            n.UserId == currentUserId &&
                            !n.IsRead);
            }
            else
            {
                ViewBag.UnreadNotifications = 0;
            }


            // =================================================
            // RECENT AUDIT LOGS
            // =================================================

            ViewBag.RecentAuditLogs =
                await _context.AuditLogs
                    .OrderByDescending(
                        a => a.CreatedDate)
                    .Take(10)
                    .ToListAsync();
        }
    }
}