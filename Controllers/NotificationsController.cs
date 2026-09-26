using System.Security.Claims;
using InventoryManagementSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Controllers
{
    [Authorize]
    public class NotificationsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public NotificationsController(
            ApplicationDbContext context)
        {
            _context = context;
        }


        // ============================================
        // NOTIFICATION CENTRE
        // ============================================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userIdClaim =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (!int.TryParse(
                    userIdClaim,
                    out int userId))
            {
                return Forbid();
            }


            var notifications =
                await _context.Notifications
                    .Where(n =>
                        n.UserId == userId)
                    .OrderByDescending(
                        n => n.CreatedDate)
                    .ToListAsync();


            return View(notifications);
        }


        // ============================================
        // MARK AS READ
        // ============================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsRead(
            int id)
        {
            var userIdClaim =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (!int.TryParse(
                    userIdClaim,
                    out int userId))
            {
                return Forbid();
            }


            var notification =
                await _context.Notifications
                    .FirstOrDefaultAsync(n =>
                        n.Id == id &&
                        n.UserId == userId);


            if (notification == null)
            {
                return NotFound();
            }


            notification.IsRead = true;

            await _context.SaveChangesAsync();


            return RedirectToAction(
                nameof(Index));
        }


        // ============================================
        // MARK ALL AS READ
        // ============================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var userIdClaim =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (!int.TryParse(
                    userIdClaim,
                    out int userId))
            {
                return Forbid();
            }


            var notifications =
                await _context.Notifications
                    .Where(n =>
                        n.UserId == userId &&
                        !n.IsRead)
                    .ToListAsync();


            foreach (var notification
                     in notifications)
            {
                notification.IsRead = true;
            }


            await _context.SaveChangesAsync();


            return RedirectToAction(
                nameof(Index));
        }
    }
}