
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Exovia.ViewModels
{
    public class StudentProfileViewModel
    {
        public string? FullName { get; set; }

        public string? Email { get; set; }

        public string? Institution { get; set; }

        public string? ProfilePicture { get; set; }

        // New property for uploading an image
        public IFormFile? ProfileImage { get; set; }

        [Display(Name = "Department")]
        public string? Department { get; set; }

        [Display(Name = "Current Semester")]
        public int? Semester { get; set; }

        [Display(Name = "About Me")]
        public string? Introduction { get; set; }
    }
}
