
using Exovia.Data;
using Exovia.Models;
using Exovia.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Exovia.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly ExoviaDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public StudentController(
            ExoviaDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public IActionResult Dashboard()
        {
            return View("~/Views/Dashboard/Student.cshtml");
        }

        // Explore other students
        public async Task<IActionResult> Explore(string? search)
        {
            var currentUserId = _userManager.GetUserId(User);

            var students = await _userManager.GetUsersInRoleAsync("Student");

            var result = students
                .Where(u => u.Id != currentUserId);

            if (!string.IsNullOrWhiteSpace(search))
            {
                result = result.Where(u =>
                    (!string.IsNullOrEmpty(u.FullName) &&
                     u.FullName.Contains(search,
                         StringComparison.OrdinalIgnoreCase))
                    ||
                    (!string.IsNullOrEmpty(u.Institution) &&
                     u.Institution.Contains(search,
                         StringComparison.OrdinalIgnoreCase))
                );
            }

            ViewBag.Search = search;

            return View(result.ToList());
        }

        // View another student's profile
        public async Task<IActionResult> ViewProfile(string id, string? returnTo)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var currentUserId = _userManager.GetUserId(User);

            if (id == currentUserId)
                return NotFound();

            var student = await _userManager.FindByIdAsync(id);

            if (student == null ||
                !await _userManager.IsInRoleAsync(student, "Student"))
            {
                return NotFound();
            }

            var profile = await _context.StudentProfiles
                .FirstOrDefaultAsync(p => p.UserId == id);

            var skills = await _context.Skills
                .Include(s => s.Category)
                .Include(s => s.Verification)
                .Where(s =>
                    s.UserId == id &&
                    (
                        s.SkillType == "Wanted" ||
                        (s.SkillType == "Offered" &&
                         s.Verification != null &&
                         s.Verification.Status == "Verified")
                    ))
                .ToListAsync();

            // Logged-in student's verified offered skills
            var myVerifiedOfferedSkills = await _context.Skills
                .Include(s => s.Verification)
                .Where(s =>
                    s.UserId == currentUserId &&
                    s.SkillType == "Offered" &&
                    s.Verification != null &&
                    s.Verification.Status == "Verified")
                .ToListAsync();

            // Feedback received by this student
            var feedbacks = await _context.Feedbacks
                .Include(f => f.Reviewer)
                .Where(f => f.ReviewedStudentId == id)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();

            var viewModel = new StudentDetailsViewModel
            {
                Student = student,
                Profile = profile,
                Skills = skills,
                MyVerifiedOfferedSkills = myVerifiedOfferedSkills,
                Feedbacks = feedbacks,
                TotalReviews = feedbacks.Count,
                AverageRating = feedbacks.Any()
                    ? feedbacks.Average(f => f.Rating)
                    : 0
            };

            ViewBag.ReturnTo = returnTo;

            return View(viewModel);
        }
    }
}
