
using Exovia.Data;
using Exovia.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Exovia.Controllers
{
    [Authorize(Roles = "Student")]
    public class VerificationController : Controller
    {
        private readonly ExoviaDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        public VerificationController(
            ExoviaDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
        }

        // Display student's Offered Skills and verification statuses
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            var skills = await _context.Skills
                .Include(s => s.Verification)
                .Include(s => s.Category)
                .Where(s => s.UserId == userId &&
                            s.SkillType == "Offered")
                .ToListAsync();

            return View(skills);
        }

        // Open verification submission page
        [HttpGet]
        public async Task<IActionResult> Submit(int skillId)
        {
            var userId = _userManager.GetUserId(User);

            var skill = await _context.Skills
                .Include(s => s.Verification)
                .FirstOrDefaultAsync(s =>
                    s.Id == skillId &&
                    s.UserId == userId &&
                    s.SkillType == "Offered");

            if (skill == null)
                return NotFound();

            if (skill.Verification?.Status == "Verified")
            {
                TempData["Error"] = "This skill is already verified.";
                return RedirectToAction("Index", "Skills");
            }

            if (skill.Verification?.Status == "Pending")
            {
                TempData["Error"] =
                    "Your verification is already pending. You cannot change documents until Admin reviews it.";

                return RedirectToAction("Index", "Skills");
            }

            // Rejected and Not Submitted skills can open this page.
            return View(skill);
        }

        // Upload or replace video and student ID
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(110_000_000)]
        public async Task<IActionResult> Submit(
            int skillId,
            IFormFile? introductionVideo,
            IFormFile? studentIdImage)
        {
            var userId = _userManager.GetUserId(User);

            var skill = await _context.Skills
                .Include(s => s.Verification)
                .FirstOrDefaultAsync(s =>
                    s.Id == skillId &&
                    s.UserId == userId &&
                    s.SkillType == "Offered");

            if (skill == null)
                return NotFound();

            if (skill.Verification?.Status == "Verified")
            {
                TempData["Error"] = "This skill is already verified.";
                return RedirectToAction("Index", "Skills");
            }

            if (skill.Verification?.Status == "Pending")
            {
                TempData["Error"] =
                    "Your verification is already pending. You cannot change documents until Admin reviews it.";

                return RedirectToAction("Index", "Skills");
            }

            var existing = skill.Verification;

            // Check required documents
            if (introductionVideo == null &&
                string.IsNullOrEmpty(existing?.IntroductionVideoPath))
            {
                ModelState.AddModelError(
                    "introductionVideo",
                    "Please upload your introduction video.");
            }

            if (studentIdImage == null &&
                string.IsNullOrEmpty(existing?.StudentIdImagePath))
            {
                ModelState.AddModelError(
                    "studentIdImage",
                    "Please upload your student ID image.");
            }

            // Validate video
            if (introductionVideo != null)
            {
                var extension = Path
                    .GetExtension(introductionVideo.FileName)
                    .ToLowerInvariant();

                if (!new[] { ".mp4", ".mov", ".webm" }.Contains(extension))
                {
                    ModelState.AddModelError(
                        "introductionVideo",
                        "Only MP4, MOV and WEBM videos are allowed.");
                }

                if (introductionVideo.Length > 100 * 1024 * 1024)
                {
                    ModelState.AddModelError(
                        "introductionVideo",
                        "Video size must not exceed 100 MB.");
                }
            }

            // Validate student ID image
            if (studentIdImage != null)
            {
                var extension = Path
                    .GetExtension(studentIdImage.FileName)
                    .ToLowerInvariant();

                if (!new[] { ".jpg", ".jpeg", ".png" }.Contains(extension))
                {
                    ModelState.AddModelError(
                        "studentIdImage",
                        "Only JPG, JPEG and PNG images are allowed.");
                }

                if (studentIdImage.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError(
                        "studentIdImage",
                        "Student ID image must not exceed 5 MB.");
                }
            }

            if (!ModelState.IsValid)
                return View(skill);

            // Create private upload folder
            var uploadFolder = Path.Combine(
                _environment.ContentRootPath,
                "PrivateUploads",
                "Verifications");

            Directory.CreateDirectory(uploadFolder);

            // Create verification record if it does not exist
            if (existing == null)
            {
                existing = new Verification
                {
                    UserId = userId!,
                    SkillId = skill.Id
                };

                _context.Verifications.Add(existing);
                skill.Verification = existing;
            }

            // Upload or replace introduction video
            if (introductionVideo != null)
            {
                var fileName = Guid.NewGuid().ToString() +
                    Path.GetExtension(introductionVideo.FileName)
                        .ToLowerInvariant();

                var filePath = Path.Combine(uploadFolder, fileName);

                using (var stream = new FileStream(
                    filePath, FileMode.Create))
                {
                    await introductionVideo.CopyToAsync(stream);
                }

                existing.IntroductionVideoPath = fileName;
            }

            // Upload or replace student ID image
            if (studentIdImage != null)
            {
                var fileName = Guid.NewGuid().ToString() +
                    Path.GetExtension(studentIdImage.FileName)
                        .ToLowerInvariant();

                var filePath = Path.Combine(uploadFolder, fileName);

                using (var stream = new FileStream(
                    filePath, FileMode.Create))
                {
                    await studentIdImage.CopyToAsync(stream);
                }

                existing.StudentIdImagePath = fileName;
            }

            // Update verification status
            existing.Status = "Pending";
            existing.SubmittedAt = DateTime.UtcNow;
            existing.ReviewedAt = null;
            existing.AdminRemarks = null;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Your verification has been submitted successfully!";

            return RedirectToAction("Index", "Skills");
        }
    }
}
