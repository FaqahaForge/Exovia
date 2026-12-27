
using Exovia.Data;
using Exovia.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Exovia.Controllers
{
    [Authorize(Roles = "Student")]
    public class SkillsController : Controller
    {
        private readonly ExoviaDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        public SkillsController(
            ExoviaDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
        }

        // Display logged-in student's skills
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            var skills = await _context.Skills
                .Include(s => s.Category)
                .Include(s => s.Verification)
                .Where(s => s.UserId == userId)
                .ToListAsync();

            return View(skills);
        }

        // Open Add Skill page
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadCategories();
            return View();
        }

        // Save new skill
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Skill skill)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(skill.Name) ||
                string.IsNullOrEmpty(skill.SkillType) ||
                skill.SkillCategoryId <= 0)
            {
                ModelState.AddModelError("", "Please complete all required fields.");
            }

            if (skill.SkillType != "Offered" &&
                skill.SkillType != "Wanted")
            {
                ModelState.AddModelError(
                    "SkillType", "Please select Offered or Wanted.");
            }

            var categoryExists = await _context.SkillCategories
                .AnyAsync(c => c.Id == skill.SkillCategoryId);

            if (!categoryExists)
            {
                ModelState.AddModelError(
                    "SkillCategoryId", "Please select a valid category.");
            }

            if (!ModelState.IsValid)
            {
                await LoadCategories(skill.SkillCategoryId);
                return View(skill);
            }

            skill.UserId = userId!;

            _context.Skills.Add(skill);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Skill added successfully!";

            return RedirectToAction(nameof(Index));
        }

        // Open Edit Skill page
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = _userManager.GetUserId(User);

            var skill = await _context.Skills
                .FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId);

            if (skill == null)
                return NotFound();

            await LoadCategories(skill.SkillCategoryId);

            return View(skill);
        }

        // Update skill
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Skill skill)
        {
            if (id != skill.Id)
                return NotFound();

            var userId = _userManager.GetUserId(User);

            var existingSkill = await _context.Skills
                .FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId);

            if (existingSkill == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(skill.Name) ||
                skill.SkillCategoryId <= 0)
            {
                ModelState.AddModelError("", "Please complete all required fields.");
            }

            if (skill.SkillType != "Offered" &&
                skill.SkillType != "Wanted")
            {
                ModelState.AddModelError(
                    "SkillType", "Please select Offered or Wanted.");
            }

            var categoryExists = await _context.SkillCategories
                .AnyAsync(c => c.Id == skill.SkillCategoryId);

            if (!categoryExists)
            {
                ModelState.AddModelError(
                    "SkillCategoryId", "Please select a valid category.");
            }

            if (!ModelState.IsValid)
            {
                await LoadCategories(skill.SkillCategoryId);
                return View(skill);
            }

            existingSkill.Name = skill.Name;
            existingSkill.Description = skill.Description;
            existingSkill.SkillType = skill.SkillType;
            existingSkill.SkillCategoryId = skill.SkillCategoryId;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Skill updated successfully!";

            return RedirectToAction(nameof(Index));
        }

        // Delete skill and its verification documents
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = _userManager.GetUserId(User);

            var skill = await _context.Skills
                .Include(s => s.Verification)
                .FirstOrDefaultAsync(s =>
                    s.Id == id && s.UserId == userId);

            if (skill == null)
                return NotFound();

            // Check whether any exchange request is linked to this skill
            var hasRequests = await _context.LearningRequests
                .AnyAsync(r => r.SkillId == id);

            if (hasRequests)
            {
                TempData["Error"] =
                    "This skill cannot be deleted because exchange requests are linked to it.";

                return RedirectToAction(nameof(Index));
            }

            string? videoFile = skill.Verification?.IntroductionVideoPath;
            string? studentIdFile = skill.Verification?.StudentIdImagePath;

            if (skill.Verification != null)
            {
                _context.Verifications.Remove(skill.Verification);
            }

            _context.Skills.Remove(skill);

            await _context.SaveChangesAsync();

            DeletePrivateFile(videoFile);
            DeletePrivateFile(studentIdFile);

            TempData["Success"] =
                "Skill and its verification documents deleted successfully!";

            return RedirectToAction(nameof(Index));
        }

        // Safely delete a file from private verification storage
        private void DeletePrivateFile(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return;

            var safeFileName = Path.GetFileName(fileName);

            if (string.IsNullOrWhiteSpace(safeFileName))
                return;

            var filePath = Path.Combine(
                _environment.ContentRootPath,
                "PrivateUploads",
                "Verifications",
                safeFileName);

            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }
        }

        // Load categories for dropdown
        private async Task LoadCategories(int? selectedCategory = null)
        {
            var categories = await _context.SkillCategories
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.Categories = new SelectList(
                categories,
                "Id",
                "Name",
                selectedCategory);
        }
    }
}
