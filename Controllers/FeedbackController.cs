
using Exovia.Data;
using Exovia.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Exovia.Controllers
{
    [Authorize(Roles = "Student")]
    public class FeedbackController : Controller
    {
        private readonly ExoviaDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public FeedbackController(
            ExoviaDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Create(int requestId)
        {
            var userId = _userManager.GetUserId(User);

            var request = await _context.LearningRequests
                .Include(r => r.Sender)
                .Include(r => r.Receiver)
                .Include(r => r.Skill)
                .FirstOrDefaultAsync(r =>
                    r.Id == requestId &&
                    r.Status == "Completed" &&
                    (r.SenderId == userId || r.ReceiverId == userId));

            if (request == null)
                return NotFound();

            var reviewedStudentId = request.SenderId == userId
                ? request.ReceiverId
                : request.SenderId;

            var alreadyReviewed = await _context.Feedbacks.AnyAsync(f =>
                f.LearningRequestId == requestId &&
                f.ReviewerId == userId);

            if (alreadyReviewed)
            {
                TempData["Error"] = "You have already submitted feedback for this exchange.";
                return RedirectToAction("Index", "LearningRequests");
            }

            ViewBag.Request = request;
            ViewBag.ReviewedStudent = await _userManager.FindByIdAsync(reviewedStudentId);

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            int requestId,
            int rating,
            string? review)
        {
            var userId = _userManager.GetUserId(User);

            var request = await _context.LearningRequests
                .FirstOrDefaultAsync(r =>
                    r.Id == requestId &&
                    r.Status == "Completed" &&
                    (r.SenderId == userId || r.ReceiverId == userId));

            if (request == null)
                return NotFound();

            if (rating < 1 || rating > 5)
            {
                TempData["Error"] = "Please select a rating between 1 and 5.";
                return RedirectToAction(nameof(Create), new { requestId });
            }

            if (review != null && review.Trim().Length > 1000)
            {
                TempData["Error"] = "Review cannot exceed 1000 characters.";
                return RedirectToAction(nameof(Create), new { requestId });
            }

            var alreadyReviewed = await _context.Feedbacks.AnyAsync(f =>
                f.LearningRequestId == requestId &&
                f.ReviewerId == userId);

            if (alreadyReviewed)
            {
                TempData["Error"] = "You have already submitted feedback for this exchange.";
                return RedirectToAction("Index", "LearningRequests");
            }

            var reviewedStudentId = request.SenderId == userId
                ? request.ReceiverId
                : request.SenderId;

            var feedback = new Feedback
            {
                ReviewerId = userId!,
                ReviewedStudentId = reviewedStudentId,
                LearningRequestId = requestId,
                Rating = rating,
                Review = string.IsNullOrWhiteSpace(review) ? null : review.Trim(),
                CreatedAt = DateTime.Now
            };

            _context.Feedbacks.Add(feedback);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Your feedback has been submitted successfully.";

            return RedirectToAction("Index", "LearningRequests");
        }
    }
}
