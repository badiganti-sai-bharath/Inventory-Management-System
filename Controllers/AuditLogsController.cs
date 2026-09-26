using InventoryManagementSystem.Authorization;
using InventoryManagementSystem.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Controllers
{
    public class AuditLogsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AuditLogsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [PermissionAuthorize("Report.View")]
        public async Task<IActionResult> Index(
            string? search,
            string? action)
        {
            var query = _context.AuditLogs
                .Include(a => a.User)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(a =>
                    a.EntityName.Contains(search) ||
                    a.Description.Contains(search) ||
                    (a.User != null &&
                     (
                         a.User.FirstName.Contains(search) ||
                         a.User.LastName.Contains(search) ||
                         a.User.Username.Contains(search)
                     )));
            }

            if (!string.IsNullOrWhiteSpace(action))
            {
                query = query.Where(a =>
                    a.Action == action);
            }

            var logs = await query
                .OrderByDescending(a => a.CreatedDate)
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.Action = action;

            return View(logs);
        }
    }
}