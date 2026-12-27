
namespace Exovia.Models
{
    public class LearningRequest
    {
        public int Id { get; set; }

        public string SenderId { get; set; } = string.Empty;

        public string ReceiverId { get; set; } = string.Empty;

        public int SkillId { get; set; }

        public string RequestType { get; set; } = string.Empty;

        public string? OfferedSkillName { get; set; }

        public string Status { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Completion Confirmation
        public bool SenderCompleted { get; set; } = false;

        public bool ReceiverCompleted { get; set; } = false;

        // Navigation properties
        public ApplicationUser? Sender { get; set; }

        public ApplicationUser? Receiver { get; set; }

        public Skill? Skill { get; set; }
    }
}
