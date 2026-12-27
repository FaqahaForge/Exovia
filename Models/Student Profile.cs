
namespace Exovia.Models
{
    public class StudentProfile
    {
        public int Id { get; set; }

        public string? UserId { get; set; }

        public string? Department { get; set; }

        public int? Semester { get; set; }

        public string? Introduction { get; set; }

        // Navigation property
        public ApplicationUser? User { get; set; }
    }
}
