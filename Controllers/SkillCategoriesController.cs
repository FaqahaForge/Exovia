
using Exovia.Data;
using Exovia.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Exovia.Controllers
{
    [Authorize(Roles = "Admin")]
    public class SkillCategoriesController : Controller
    {
        private readonly ExoviaDbContext _context;

        public SkillCategoriesController(ExoviaDbContext context)
        {
            _context = context;
        }

        // Show all categories
        public async Task<IActionResult> Index()
        {
            var categories = await _context.SkillCategories
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(categories);
        }

        // Add category - GET
        public IActionResult Create()
        {
            return View();
        }

        // Add category - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SkillCategory category)
        {
            category.Name = category.Name?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(category.Name))
            {
                ModelState.AddModelError("Name", "Category name is required.");
            }

            bool exists = await _context.SkillCategories
                .AnyAsync(c => c.Name.ToLower() == category.Name.ToLower());

            if (exists)
            {
                ModelState.AddModelError("Name", "This category already exists.");
            }

            if (!ModelState.IsValid)
            {
                return View(category);
            }

            _context.SkillCategories.Add(category);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Category added successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Edit category - GET
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _context.SkillCategories.FindAsync(id);

            if (category == null)
            {
                return NotFound();
            }

            return View(category);
        }

        // Edit category - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, SkillCategory category)
        {
            if (id != category.Id)
            {
                return NotFound();
            }

            category.Name = category.Name?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(category.Name))
            {
                ModelState.AddModelError("Name", "Category name is required.");
            }

            bool exists = await _context.SkillCategories
                .AnyAsync(c => c.Id != id &&
                               c.Name.ToLower() == category.Name.ToLower());

            if (exists)
            {
                ModelState.AddModelError("Name", "This category already exists.");
            }

            if (!ModelState.IsValid)
            {
                return View(category);
            }

            var existingCategory = await _context.SkillCategories.FindAsync(id);

            if (existingCategory == null)
            {
                return NotFound();
            }

            existingCategory.Name = category.Name;
            existingCategory.Description = category.Description;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Category updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Delete category
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _context.SkillCategories.FindAsync(id);

            if (category == null)
            {
                return NotFound();
            }

            bool isUsed = await _context.Skills
                .AnyAsync(s => s.SkillCategoryId == id);

            if (isUsed)
            {
                TempData["Error"] =
                    "This category cannot be deleted because students are using it.";

                return RedirectToAction(nameof(Index));
            }

            _context.SkillCategories.Remove(category);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Category deleted successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
