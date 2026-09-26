using InventoryManagementSystem.Authorization;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Controllers
{
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CategoriesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ============================================================
        // INDEX
        // ============================================================

        [PermissionAuthorize("Category.View")]
        public async Task<IActionResult> Index()
        {
            var categories = await _context.Categories
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(categories);
        }

        // ============================================================
        // DETAILS - GET
        // ============================================================

        [PermissionAuthorize("Category.View")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var category = await _context.Categories
                .Include(c => c.Assets)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
            {
                return NotFound();
            }

            return View(category);
        }

        // ============================================================
        // CREATE - GET
        // ============================================================

        [PermissionAuthorize("Category.Create")]
        public IActionResult Create()
        {
            var category = new Category
            {
                IsActive = true
            };

            return View(category);
        }

        // ============================================================
        // CREATE - POST
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("Category.Create")]
        public async Task<IActionResult> Create(
            [Bind("Name,Description,IsActive")] Category category)
        {
            // Remove unwanted spaces
            category.Name = category.Name?.Trim() ?? string.Empty;

            // Validate duplicate category name
            if (!string.IsNullOrWhiteSpace(category.Name))
            {
                bool exists = await _context.Categories
                    .AnyAsync(c => c.Name.ToLower() == category.Name.ToLower());

                if (exists)
                {
                    ModelState.AddModelError(
                        "Name",
                        "A category with this name already exists.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(category);
            }

            category.CreatedDate = DateTime.Now;

            _context.Categories.Add(category);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Category created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // ============================================================
        // EDIT - GET
        // ============================================================

        [PermissionAuthorize("Category.Edit")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
            {
                return NotFound();
            }

            return View(category);
        }

        // ============================================================
        // EDIT - POST
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("Category.Edit")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Name,Description,IsActive,CreatedDate")] Category category)
        {
            if (id != category.Id)
            {
                return NotFound();
            }

            // Remove unwanted spaces
            category.Name = category.Name?.Trim() ?? string.Empty;

            // Check duplicate category name
            if (!string.IsNullOrWhiteSpace(category.Name))
            {
                bool exists = await _context.Categories
                    .AnyAsync(c =>
                        c.Id != category.Id &&
                        c.Name.ToLower() == category.Name.ToLower());

                if (exists)
                {
                    ModelState.AddModelError(
                        "Name",
                        "A category with this name already exists.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(category);
            }

            var existingCategory = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == id);

            if (existingCategory == null)
            {
                return NotFound();
            }

            existingCategory.Name = category.Name;
            existingCategory.Description = category.Description;
            existingCategory.IsActive = category.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Category updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // ============================================================
        // DELETE - GET
        // ============================================================

        [PermissionAuthorize("Category.Delete")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var category = await _context.Categories
                .Include(c => c.Assets)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
            {
                return NotFound();
            }

            return View(category);
        }

        // ============================================================
        // DELETE - POST
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [PermissionAuthorize("Category.Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var category = await _context.Categories
                .Include(c => c.Assets)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
            {
                return NotFound();
            }

            // Do not delete category if assets are associated
            if (category.Assets != null && category.Assets.Any())
            {
                TempData["ErrorMessage"] =
                    "This category cannot be deleted because assets are associated with it. Deactivate the category instead.";

                return RedirectToAction(nameof(Delete), new { id });
            }

            _context.Categories.Remove(category);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Category deleted successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}