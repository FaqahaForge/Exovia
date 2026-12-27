
using Exovia.Data;
using Exovia.Models;
using Exovia.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Exovia.Controllers
{
    [Authorize]
    public class StudentProfileController : Controller
    {
        private readonly ExoviaDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        public StudentProfileController(
            ExoviaDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var profile = await _context.StudentProfiles
                .FirstOrDefaultAsync(p => p.UserId == user.Id);

            var model = new StudentProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email,
                Institution = user.Institution,
                ProfilePicture = user.ProfilePicture,
                Department = profile?.Department,
                Semester = profile?.Semester,
                Introduction = profile?.Introduction
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var profile = await _context.StudentProfiles
                .FirstOrDefaultAsync(p => p.UserId == user.Id);

            var model = new StudentProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email,
                Institution = user.Institution,
                ProfilePicture = user.ProfilePicture,
                Department = profile?.Department,
                Semester = profile?.Semester,
                Introduction = profile?.Introduction
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(StudentProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (model.Semester.HasValue &&
                (model.Semester < 1 || model.Semester > 12))
            {
                ModelState.AddModelError(
                    nameof(model.Semester),
                    "Semester must be between 1 and 12.");
            }

            string? newImagePath = null;

            // Validate uploaded image
            if (model.ProfileImage != null &&
                model.ProfileImage.Length > 0)
            {
                var allowedExtensions = new[]
                {
                    ".jpg", ".jpeg", ".png", ".webp"
                };

                var extension = Path.GetExtension(
                    model.ProfileImage.FileName).ToLowerInvariant();

                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError(
                        nameof(model.ProfileImage),
                        "Only JPG, JPEG, PNG and WEBP images are allowed.");
                }
                else if (model.ProfileImage.Length > 2 * 1024 * 1024)
                {
                    ModelState.AddModelError(
                        nameof(model.ProfileImage),
                        "Image size must not exceed 2 MB.");
                }
            }

            if (!ModelState.IsValid)
                return View(model);

            // Save uploaded image
            if (model.ProfileImage != null &&
                model.ProfileImage.Length > 0)
            {
                var extension = Path.GetExtension(
                    model.ProfileImage.FileName).ToLowerInvariant();

                var fileName = Guid.NewGuid().ToString("N") + extension;

                var uploadsFolder = Path.Combine(
                    _environment.WebRootPath,
                    "uploads",
                    "profiles");

                Directory.CreateDirectory(uploadsFolder);

                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await model.ProfileImage.CopyToAsync(stream);
                }

                newImagePath = "/uploads/profiles/" + fileName;
            }

            user.FullName = model.FullName;
            user.Institution = model.Institution;

            if (newImagePath != null)
            {
                user.ProfilePicture = newImagePath;
            }

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }

            var profile = await _context.StudentProfiles
                .FirstOrDefaultAsync(p => p.UserId == user.Id);

            if (profile == null)
            {
                profile = new StudentProfile
                {
                    UserId = user.Id
                };

                _context.StudentProfiles.Add(profile);
            }

            profile.Department = model.Department;
            profile.Semester = model.Semester;
            profile.Introduction = model.Introduction;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Your profile has been updated successfully!";

            return RedirectToAction(nameof(Index));
        }
    }
}
