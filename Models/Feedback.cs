
namespace Exovia.Models
{
    public class Feedback
    {
        public int Id { get; set; }

        public string ReviewerId { get; set; } = string.Empty;

        public string ReviewedStudentId { get; set; } = string.Empty;

        public int LearningRequestId { get; set; }

        public int Rating { get; set; }

        public string? Review { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation properties
        public ApplicationUser? Reviewer { get; set; }

        public ApplicationUser? ReviewedStudent { get; set; }

        public LearningRequest? LearningRequest { get; set; }
    }
}
