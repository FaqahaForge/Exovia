
namespace Exovia.Models
{
    public class Skill
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        // Offered or Wanted
        public string SkillType { get; set; } = string.Empty;

        public int SkillCategoryId { get; set; }

        public string UserId { get; set; } = string.Empty;

        // Navigation properties
        public SkillCategory? Category { get; set; }

        public ApplicationUser? User { get; set; }

        // One skill can have one verification record
        public Verification? Verification { get; set; }
    }
}
