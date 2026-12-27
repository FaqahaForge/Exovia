
namespace Exovia.Models
{
    public class Verification
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;

        // Skill being verified
        public int? SkillId { get; set; }

        public string? IntroductionVideoPath { get; set; }

        public string? StudentIdImagePath { get; set; }

        public string Status { get; set; } = "Not Submitted";

        public string? AdminRemarks { get; set; }

        public DateTime? SubmittedAt { get; set; }

        public DateTime? ReviewedAt { get; set; }

        // Navigation properties
        public ApplicationUser? User { get; set; }

        public Skill? Skill { get; set; }
    }
}
