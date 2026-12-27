
using Microsoft.AspNetCore.Identity;

namespace Exovia.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string? FullName { get; set; }

        public string? Institution { get; set; }

        public string? ProfilePicture { get; set; }

        // Email OTP verification
        public string? EmailOtpHash { get; set; }

        public DateTime? EmailOtpExpiry { get; set; }

        public int EmailOtpAttempts { get; set; } = 0;
    }
}
