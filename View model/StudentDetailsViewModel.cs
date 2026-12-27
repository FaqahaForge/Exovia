
using Exovia.Models;

namespace Exovia.ViewModels
{
    public class StudentDetailsViewModel
    {
        public ApplicationUser Student { get; set; } = null!;

        public StudentProfile? Profile { get; set; }

        public List<Skill> Skills { get; set; } = new();

        public List<Skill> MyVerifiedOfferedSkills { get; set; } = new();

        public List<Feedback> Feedbacks { get; set; } = new();

        public double AverageRating { get; set; }

        public int TotalReviews { get; set; }
    }
}
