
namespace Exovia.Models
{
    public class Report
    {
        public int Id { get; set; }

        public string ReporterId { get; set; } = string.Empty;

        public string ReportedUserId { get; set; } = string.Empty;

        public int? MessageId { get; set; }

        public string Reason { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string Status { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public string? AdminRemarks { get; set; }

        // Navigation properties
        public ApplicationUser? Reporter { get; set; }

        public ApplicationUser? ReportedUser { get; set; }

        public Message? Message { get; set; }
    }
}
