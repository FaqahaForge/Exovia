
using Exovia.Data;
using Exovia.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Exovia.Controllers
{
    [Authorize(Roles = "Student")]
    public class MessagesController : Controller
    {
        private readonly ExoviaDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MessagesController(
            ExoviaDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Show all accepted exchange requests with chat access
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            var requests = await _context.LearningRequests
                .Include(r => r.Skill)
                .Include(r => r.Sender)
                .Include(r => r.Receiver)
                .Where(r =>
                    r.Status == "Accepted" &&
                    (r.SenderId == userId || r.ReceiverId == userId))
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            var unreadCounts = await _context.Messages
                .Where(m =>
                    m.ReceiverId == userId &&
                    !m.IsRead)
                .GroupBy(m => m.LearningRequestId)
                .Select(g => new
                {
                    RequestId = g.Key,
                    Count = g.Count()
                })
                .ToDictionaryAsync(
                    x => x.RequestId,
                    x => x.Count
                );

            ViewBag.UnreadCounts = unreadCounts;

            return View(requests);
        }

        // Open chat for an accepted exchange request
        public async Task<IActionResult> Chat(int requestId)
        {
            var userId = _userManager.GetUserId(User);

            var request = await _context.LearningRequests
                .Include(r => r.Skill)
                .Include(r => r.Sender)
                .Include(r => r.Receiver)
                .FirstOrDefaultAsync(r =>
                    r.Id == requestId &&
                    r.Status == "Accepted" &&
                    (r.SenderId == userId || r.ReceiverId == userId));

            if (request == null)
                return NotFound();

            var messages = await _context.Messages
                .Include(m => m.Sender)
                .Where(m => m.LearningRequestId == requestId)
                .OrderBy(m => m.SentAt)
                .ToListAsync();

            // Mark incoming messages as read
            var unreadMessages = messages
                .Where(m => m.ReceiverId == userId && !m.IsRead)
                .ToList();

            foreach (var message in unreadMessages)
            {
                message.IsRead = true;
            }

            if (unreadMessages.Any())
            {
                await _context.SaveChangesAsync();
            }

            ViewBag.Request = request;

            return View(messages);
        }

        // Send a message
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(int requestId, string content)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrWhiteSpace(content))
            {
                TempData["Error"] = "Please enter a message.";
                return RedirectToAction(nameof(Chat), new { requestId });
            }

            var request = await _context.LearningRequests
                .FirstOrDefaultAsync(r =>
                    r.Id == requestId &&
                    r.Status == "Accepted" &&
                    (r.SenderId == userId || r.ReceiverId == userId));

            if (request == null)
                return NotFound();

            var receiverId = request.SenderId == userId
                ? request.ReceiverId
                : request.SenderId;

            var message = new Message
            {
                SenderId = userId!,
                ReceiverId = receiverId,
                LearningRequestId = requestId,
                Content = content.Trim(),
                SentAt = DateTime.Now,
                IsRead = false
            };

            _context.Messages.Add(message);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Chat), new { requestId });
        }

        // Report a message
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReportMessage(
            int messageId,
            string reason,
            string? description)
        {
            var userId = _userManager.GetUserId(User);

            var message = await _context.Messages
                .Include(m => m.LearningRequest)
                .FirstOrDefaultAsync(m => m.Id == messageId);

            if (message == null)
                return NotFound();

            // Only the receiver can report this message
            if (message.ReceiverId != userId ||
                message.LearningRequest == null ||
                message.LearningRequest.Status != "Accepted")
            {
                return Forbid();
            }

            var allowedReasons = new[]
            {
                "Harassment",
                "Abusive Language",
                "Spam",
                "Inappropriate Content",
                "Other"
            };

            if (!allowedReasons.Contains(reason))
            {
                TempData["Error"] = "Please select a valid report reason.";
                return RedirectToAction(nameof(Chat),
                    new { requestId = message.LearningRequestId });
            }

            if (description != null && description.Trim().Length > 500)
            {
                TempData["Error"] = "Description cannot exceed 500 characters.";
                return RedirectToAction(nameof(Chat),
                    new { requestId = message.LearningRequestId });
            }

            var alreadyReported = await _context.Reports.AnyAsync(r =>
                r.MessageId == messageId &&
                r.ReporterId == userId);

            if (alreadyReported)
            {
                TempData["Error"] = "You have already reported this message.";
                return RedirectToAction(nameof(Chat),
                    new { requestId = message.LearningRequestId });
            }

            var report = new Report
            {
                ReporterId = userId!,
                ReportedUserId = message.SenderId,
                MessageId = message.Id,
                Reason = reason,
                Description = string.IsNullOrWhiteSpace(description)
                    ? null
                    : description.Trim(),
                Status = "Pending",
                CreatedAt = DateTime.Now
            };

            _context.Reports.Add(report);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Message reported successfully. Admin will review it.";

            return RedirectToAction(nameof(Chat),
                new { requestId = message.LearningRequestId });
        }
    }
}
