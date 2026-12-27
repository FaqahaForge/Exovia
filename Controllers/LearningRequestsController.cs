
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
    public class LearningRequestsController : Controller
    {
        private readonly ExoviaDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public LearningRequestsController(
            ExoviaDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var currentUserId = _userManager.GetUserId(User);

            if (currentUserId == null)
                return Challenge();

            var viewModel = new ExchangeRequestsViewModel
            {
                SentRequests = await _context.LearningRequests
                    .Include(r => r.Skill)
                    .Include(r => r.Receiver)
                    .Where(r => r.SenderId == currentUserId)
                    .OrderByDescending(r => r.CreatedAt)
                    .ToListAsync(),

                ReceivedRequests = await _context.LearningRequests
                    .Include(r => r.Skill)
                    .Include(r => r.Sender)
                    .Where(r => r.ReceiverId == currentUserId)
                    .OrderByDescending(r => r.CreatedAt)
                    .ToListAsync(),

                FeedbackSubmittedRequestIds = (await _context.Feedbacks
                    .Where(f => f.ReviewerId == currentUserId)
                    .Select(f => f.LearningRequestId)
                    .ToListAsync())
                    .ToHashSet()
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Accept(int id)
        {
            var currentUserId = _userManager.GetUserId(User);

            if (currentUserId == null)
                return Challenge();

            var request = await _context.LearningRequests
                .Include(r => r.Skill)
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.ReceiverId == currentUserId);

            if (request == null)
                return NotFound();

            if (request.Status != "Pending")
            {
                TempData["Error"] = "This request has already been processed.";
                return RedirectToAction(nameof(Index));
            }

            var receiver = await _userManager.FindByIdAsync(currentUserId);

            request.Status = "Accepted";

            _context.Notifications.Add(new Notification
            {
                UserId = request.SenderId,
                Title = "Exchange Request Accepted",
                Message = $"{receiver?.FullName ?? "A student"} accepted your request for {request.Skill?.Name ?? "a skill"}.",
                IsRead = false,
                CreatedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = "Exchange request accepted successfully!";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var currentUserId = _userManager.GetUserId(User);

            if (currentUserId == null)
                return Challenge();

            var request = await _context.LearningRequests
                .Include(r => r.Skill)
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.ReceiverId == currentUserId);

            if (request == null)
                return NotFound();

            if (request.Status != "Pending")
            {
                TempData["Error"] = "This request has already been processed.";
                return RedirectToAction(nameof(Index));
            }

            var receiver = await _userManager.FindByIdAsync(currentUserId);

            request.Status = "Rejected";

            _context.Notifications.Add(new Notification
            {
                UserId = request.SenderId,
                Title = "Exchange Request Rejected",
                Message = $"{receiver?.FullName ?? "A student"} declined your request for {request.Skill?.Name ?? "a skill"}.",
                IsRead = false,
                CreatedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = "Exchange request rejected.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmCompletion(int id)
        {
            var currentUserId = _userManager.GetUserId(User);

            if (currentUserId == null)
                return Challenge();

            var request = await _context.LearningRequests
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    (r.SenderId == currentUserId ||
                     r.ReceiverId == currentUserId));

            if (request == null)
                return NotFound();

            if (request.Status != "Accepted")
            {
                TempData["Error"] = "This exchange cannot be marked as completed.";
                return RedirectToAction(nameof(Index));
            }

            if (request.SenderId == currentUserId)
            {
                if (request.SenderCompleted)
                {
                    TempData["Error"] = "You have already confirmed completion.";
                    return RedirectToAction(nameof(Index));
                }

                request.SenderCompleted = true;
            }
            else
            {
                if (request.ReceiverCompleted)
                {
                    TempData["Error"] = "You have already confirmed completion.";
                    return RedirectToAction(nameof(Index));
                }

                request.ReceiverCompleted = true;
            }

            if (request.SenderCompleted && request.ReceiverCompleted)
            {
                request.Status = "Completed";

                _context.Notifications.AddRange(
                    new Notification
                    {
                        UserId = request.SenderId,
                        Title = "Exchange Completed",
                        Message = "Both students confirmed completion. You can now submit feedback.",
                        IsRead = false,
                        CreatedAt = DateTime.Now
                    },
                    new Notification
                    {
                        UserId = request.ReceiverId,
                        Title = "Exchange Completed",
                        Message = "Both students confirmed completion. You can now submit feedback.",
                        IsRead = false,
                        CreatedAt = DateTime.Now
                    }
                );

                TempData["Success"] = "Exchange completed! Both students confirmed.";
            }
            else
            {
                var otherStudentId = request.SenderId == currentUserId
                    ? request.ReceiverId
                    : request.SenderId;

                _context.Notifications.Add(new Notification
                {
                    UserId = otherStudentId,
                    Title = "Completion Confirmation Requested",
                    Message = "The other student has marked this exchange as completed. Please confirm it.",
                    IsRead = false,
                    CreatedAt = DateTime.Now
                });

                TempData["Success"] = "Your confirmation is saved. Waiting for the other student.";
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(int skillId, string requestType)
        {
            var currentUserId = _userManager.GetUserId(User);

            if (currentUserId == null)
                return Challenge();

            if (requestType != "OneSided" &&
                requestType != "TwoSided")
            {
                return BadRequest("Invalid request type.");
            }

            var targetSkill = await _context.Skills
                .Include(s => s.Verification)
                .FirstOrDefaultAsync(s => s.Id == skillId);

            if (targetSkill == null ||
                targetSkill.SkillType != "Offered" ||
                targetSkill.UserId == currentUserId ||
                targetSkill.Verification == null ||
                targetSkill.Verification.Status != "Verified")
            {
                TempData["Error"] = "This offered skill is not available for exchange.";
                return RedirectToAction("Explore", "Student");
            }

            string? offeredSkillName = null;

            if (requestType == "TwoSided")
            {
                var myVerifiedSkill = await _context.Skills
                    .Include(s => s.Verification)
                    .FirstOrDefaultAsync(s =>
                        s.UserId == currentUserId &&
                        s.SkillType == "Offered" &&
                        s.Verification != null &&
                        s.Verification.Status == "Verified");

                if (myVerifiedSkill == null)
                {
                    TempData["Error"] = "You need at least one verified offered skill for a Two-Sided Exchange.";

                    return RedirectToAction("ViewProfile", "Student",
                        new { id = targetSkill.UserId });
                }

                offeredSkillName = myVerifiedSkill.Name;
            }

            var existingRequest = await _context.LearningRequests
                .AnyAsync(r =>
                    r.SenderId == currentUserId &&
                    r.SkillId == skillId &&
                    r.RequestType == requestType &&
                    r.Status == "Pending");

            if (existingRequest)
            {
                TempData["Error"] = "You have already sent a pending request for this skill.";

                return RedirectToAction("ViewProfile", "Student",
                    new { id = targetSkill.UserId });
            }

            var sender = await _userManager.FindByIdAsync(currentUserId);

            var request = new LearningRequest
            {
                SenderId = currentUserId,
                ReceiverId = targetSkill.UserId,
                SkillId = targetSkill.Id,
                RequestType = requestType,
                OfferedSkillName = offeredSkillName,
                Status = "Pending",
                CreatedAt = DateTime.Now
            };

            _context.LearningRequests.Add(request);

            _context.Notifications.Add(new Notification
            {
                UserId = targetSkill.UserId,
                Title = "New Exchange Request",
                Message = $"{sender?.FullName ?? "A student"} sent you a {requestType} exchange request for {targetSkill.Name}.",
                IsRead = false,
                CreatedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = "Exchange request sent successfully!";

            return RedirectToAction("ViewProfile", "Student",
                new { id = targetSkill.UserId });
        }
    }
}
