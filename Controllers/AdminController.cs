
using Exovia.Data;
using Exovia.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Exovia.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ExoviaDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public AdminController(
            ExoviaDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        public async Task<IActionResult> Dashboard()
        {
            // PLATFORM STATISTICS

            var studentRole = await _context.Roles
                .FirstOrDefaultAsync(r => r.Name == "Student");

            ViewBag.TotalStudents = studentRole == null
                ? 0
                : await _context.UserRoles.CountAsync(
                    ur => ur.RoleId == studentRole.Id);

            ViewBag.TotalSkills = await _context.Skills.CountAsync();

            ViewBag.TotalLearningRequests =
                await _context.LearningRequests.CountAsync();

            ViewBag.TotalMessages = await _context.Messages.CountAsync();

            ViewBag.PendingReports = await _context.Reports
                .CountAsync(r => r.Status == "Pending");

            // VERIFICATION STATISTICS

            ViewBag.TotalVerifications = await _context.Verifications
                .CountAsync(v => v.SubmittedAt != null);

            ViewBag.PendingVerifications = await _context.Verifications
                .CountAsync(v => v.Status == "Pending");

            ViewBag.ApprovedVerifications = await _context.Verifications
                .CountAsync(v => v.Status == "Verified");

            ViewBag.RejectedVerifications = await _context.Verifications
                .CountAsync(v => v.Status == "Rejected");

            return View("~/Views/Dashboard/Admin.cshtml");
        }

        public async Task<IActionResult> LearningRequests()
        {
            var requests = await _context.LearningRequests
                .Include(r => r.Skill)
                .Include(r => r.Sender)
                .Include(r => r.Receiver)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(requests);
        }

        // REPORTED MESSAGES - ADMIN MODERATION

        public async Task<IActionResult> Reports()
        {
            var reports = await _context.Reports
                .Include(r => r.Reporter)
                .Include(r => r.ReportedUser)
                .Include(r => r.Message)
                    .ThenInclude(m => m!.Sender)
                .Include(r => r.Message)
                    .ThenInclude(m => m!.LearningRequest)
                        .ThenInclude(lr => lr!.Skill)
                .OrderBy(r => r.Status == "Pending" ? 0 : 1)
                .ThenByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View("~/Views/Admin/Reports.cshtml", reports);
        }

        public async Task<IActionResult> PendingVerifications()
        {
            var pendingVerifications = await _context.Verifications
                .Include(v => v.Skill)
                    .ThenInclude(s => s!.Category)
                .Include(v => v.User)
                .Where(v => v.Status == "Pending")
                .OrderByDescending(v => v.SubmittedAt)
                .ToListAsync();

            return View(
                "~/Views/Admin/PendingVerifications.cshtml",
                pendingVerifications
            );
        }

        public async Task<IActionResult> VerificationHistory()
        {
            var verifications = await _context.Verifications
                .Include(v => v.User)
                .Include(v => v.Skill)
                    .ThenInclude(s => s.Category)
                .OrderByDescending(v => v.SubmittedAt)
                .ToListAsync();

            return View(verifications);
        }

        public async Task<IActionResult> ViewVideo(int id)
        {
            var verification = await _context.Verifications
                .FirstOrDefaultAsync(v => v.Id == id);

            if (verification == null ||
                string.IsNullOrWhiteSpace(verification.IntroductionVideoPath))
                return NotFound();

            var fileName = Path.GetFileName(verification.IntroductionVideoPath);

            var filePath = Path.Combine(
                _environment.ContentRootPath,
                "PrivateUploads",
                "Verifications",
                fileName);

            if (!System.IO.File.Exists(filePath))
                return NotFound();

            var extension = Path.GetExtension(fileName).ToLowerInvariant();

            var contentType = extension switch
            {
                ".mp4" => "video/mp4",
                ".mov" => "video/quicktime",
                ".webm" => "video/webm",
                _ => "application/octet-stream"
            };

            return PhysicalFile(filePath, contentType, enableRangeProcessing: true);
        }

        public async Task<IActionResult> ViewStudentId(int id)
        {
            var verification = await _context.Verifications
                .FirstOrDefaultAsync(v => v.Id == id);

            if (verification == null ||
                string.IsNullOrWhiteSpace(verification.StudentIdImagePath))
                return NotFound();

            var fileName = Path.GetFileName(verification.StudentIdImagePath);

            var filePath = Path.Combine(
                _environment.ContentRootPath,
                "PrivateUploads",
                "Verifications",
                fileName);

            if (!System.IO.File.Exists(filePath))
                return NotFound();

            var extension = Path.GetExtension(fileName).ToLowerInvariant();

            var contentType = extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                _ => "application/octet-stream"
            };

            return PhysicalFile(filePath, contentType);
        }

        // APPROVE SKILL + NOTIFICATION

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var verification = await _context.Verifications
                .Include(v => v.Skill)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (verification == null)
                return NotFound();

            if (verification.Status != "Pending")
            {
                TempData["Error"] = "This request is no longer pending.";
                return RedirectToAction(nameof(PendingVerifications));
            }

            verification.Status = "Verified";
            verification.AdminRemarks = null;
            verification.ReviewedAt = DateTime.UtcNow;

            var skillName = verification.Skill?.Name ?? "Your skill";

            var notification = new Notification
            {
                UserId = verification.UserId,
                Title = "Skill Verification Approved",
                Message = $"Congratulations! Your skill '{skillName}' has been verified successfully. You can now receive exchange requests for this skill.",
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

            _context.Notifications.Add(notification);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Skill verification approved successfully!";

            return RedirectToAction(nameof(PendingVerifications));
        }

        // REJECT SKILL + NOTIFICATION

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string remarks)
        {
            var verification = await _context.Verifications
                .Include(v => v.Skill)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (verification == null)
                return NotFound();

            if (verification.Status != "Pending")
            {
                TempData["Error"] = "This request is no longer pending.";
                return RedirectToAction(nameof(PendingVerifications));
            }

            if (string.IsNullOrWhiteSpace(remarks))
            {
                TempData["Error"] = "Please enter a rejection reason.";
                return RedirectToAction(nameof(PendingVerifications));
            }

            verification.Status = "Rejected";
            verification.AdminRemarks = remarks.Trim();
            verification.ReviewedAt = DateTime.UtcNow;

            var skillName = verification.Skill?.Name ?? "Your skill";

            var notification = new Notification
            {
                UserId = verification.UserId,
                Title = "Skill Verification Rejected",
                Message = $"Your skill '{skillName}' verification was rejected. Admin remarks: {remarks.Trim()}. Please review the remarks and resubmit your documents.",
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

            _context.Notifications.Add(notification);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Skill verification rejected.";

            return RedirectToAction(nameof(PendingVerifications));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateReportStatus(int id, string status, string? remarks)
        {
            var report = await _context.Reports.FirstOrDefaultAsync(r => r.Id == id);

            if (report == null)
                return NotFound();

            if (report.Status != "Pending")
            {
                TempData["Error"] = "This report has already been reviewed.";
                return RedirectToAction(nameof(Reports));
            }

            if (status != "Resolved" && status != "Dismissed")
                return BadRequest();

            if (remarks != null && remarks.Trim().Length > 500)
            {
                TempData["Error"] = "Remarks cannot exceed 500 characters.";
                return RedirectToAction(nameof(Reports));
            }

            report.Status = status;
            report.AdminRemarks = string.IsNullOrWhiteSpace(remarks)
                ? null
                : remarks.Trim();

            await _context.SaveChangesAsync();

            report.Status = status;
            report.AdminRemarks = string.IsNullOrWhiteSpace(remarks)
                ? null
                : remarks.Trim();

            // Notify the student who submitted the report
            var notification = new Notification
            {
                UserId = report.ReporterId,
                Title = "Report Reviewed",

                Message = (status == "Resolved"
    ? "Your report has been resolved."
    : "Your report has been dismissed.")
    + (string.IsNullOrWhiteSpace(report.AdminRemarks)
        ? ""
        : " Admin Remarks: " + report.AdminRemarks),

                CreatedAt = DateTime.UtcNow
            };

            _context.Notifications.Add(notification);

            await _context.SaveChangesAsync();


            TempData["Success"] = status == "Resolved"
                ? "Report resolved successfully."
                : "Report dismissed successfully.";

            return RedirectToAction(nameof(Reports));
        }

    }

}
