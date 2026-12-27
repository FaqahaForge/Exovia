
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using Exovia.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Exovia.Areas.Identity.Pages.Account
{
    public class VerifyEmailOtpModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailSender _emailSender;

        public VerifyEmailOtpModel(
            UserManager<ApplicationUser> userManager,
            IEmailSender emailSender)
        {
            _userManager = userManager;
            _emailSender = emailSender;
        }

        [BindProperty]
        public string? Email { get; set; }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string? Message { get; set; }

        public bool VerificationSuccessful { get; set; }

        public int RemainingSeconds { get; set; }

        public class InputModel
        {
            [Required]
            [RegularExpression(@"^\d{6}$",
                ErrorMessage = "Please enter a valid 6-digit OTP.")]
            [Display(Name = "Enter OTP")]
            public string Otp { get; set; } = "";
        }

        public async Task OnGetAsync(string? email)
        {
            Email = email;
            await LoadRemainingSecondsAsync();
        }

        private async Task LoadRemainingSecondsAsync()
        {
            RemainingSeconds = 0;

            if (string.IsNullOrWhiteSpace(Email))
                return;

            var user = await _userManager.FindByEmailAsync(Email);

            if (user?.EmailOtpExpiry != null)
            {
                RemainingSeconds = Math.Max(
                    0,
                    (int)Math.Ceiling(
                        (user.EmailOtpExpiry.Value - DateTime.UtcNow)
                        .TotalSeconds
                    )
                );
            }
        }

        // VERIFY OTP
        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid ||
                string.IsNullOrWhiteSpace(Email))
            {
                await LoadRemainingSecondsAsync();
                return Page();
            }

            var user = await _userManager.FindByEmailAsync(Email);

            if (user == null ||
                string.IsNullOrEmpty(user.EmailOtpHash))
            {
                Message = "Invalid or expired OTP.";
                return Page();
            }

            if (user.EmailOtpExpiry == null ||
                user.EmailOtpExpiry <= DateTime.UtcNow)
            {
                user.EmailOtpHash = null;
                user.EmailOtpExpiry = null;

                await _userManager.UpdateAsync(user);

                Message = "Your OTP has expired. Please request a new one.";
                return Page();
            }

            await LoadRemainingSecondsAsync();

            if (user.EmailOtpAttempts >= 5)
            {
                Message = "Too many incorrect attempts. Please request a new OTP.";
                return Page();
            }

            var storedParts = user.EmailOtpHash.Split('.');

            if (storedParts.Length != 2)
            {
                Message = "Invalid or expired OTP.";
                return Page();
            }

            byte[] salt = Convert.FromBase64String(storedParts[0]);
            byte[] storedHash = Convert.FromBase64String(storedParts[1]);

            byte[] otpBytes = Encoding.UTF8.GetBytes(Input.Otp);
            byte[] combined = salt.Concat(otpBytes).ToArray();
            byte[] enteredHash = SHA256.HashData(combined);

            if (!CryptographicOperations.FixedTimeEquals(
                storedHash, enteredHash))
            {
                user.EmailOtpAttempts++;

                await _userManager.UpdateAsync(user);

                Message = "Incorrect OTP. Please try again.";
                return Page();
            }

            var token = await _userManager
                .GenerateEmailConfirmationTokenAsync(user);

            var result = await _userManager
                .ConfirmEmailAsync(user, token);

            if (!result.Succeeded)
            {
                Message = "Email verification failed. Please try again.";
                return Page();
            }

            user.EmailOtpHash = null;
            user.EmailOtpExpiry = null;
            user.EmailOtpAttempts = 0;

            await _userManager.UpdateAsync(user);

            // SUCCESSFUL VERIFICATION
            VerificationSuccessful = true;

            Message = "Your email has been successfully verified! " +
                      "You can now log in to Exovia.";

            return Page();
        }

        // RESEND OTP
        // VERIFY BUTTON HANDLER
        public async Task<IActionResult> OnPostVerifyAsync()
        {
            return await OnPostAsync();
        }
        public async Task<IActionResult> OnPostResendAsync()
        {
            if (string.IsNullOrWhiteSpace(Email))
            {
                Message = "Email address is missing.";
                return Page();
            }

            var user = await _userManager.FindByEmailAsync(Email);

            if (user == null || user.EmailConfirmed)
            {
                Message = "Unable to resend OTP.";
                return Page();
            }

            // Do not allow another OTP while the current one is valid.
            if (user.EmailOtpExpiry != null &&
                user.EmailOtpExpiry > DateTime.UtcNow)
            {
                Message = "Your current OTP is still valid.";
                await LoadRemainingSecondsAsync();
                return Page();
            }

            // Generate a fresh 6-digit OTP.
            var otp = RandomNumberGenerator.GetInt32(100000, 1000000);

            // Generate a new random salt.
            var salt = RandomNumberGenerator.GetBytes(16);

            // Hash the OTP with the salt.
            var otpBytes = Encoding.UTF8.GetBytes(otp.ToString());
            var combined = salt.Concat(otpBytes).ToArray();
            var hash = SHA256.HashData(combined);

            // Store the new OTP hash.
            user.EmailOtpHash =
                Convert.ToBase64String(salt) + "." +
                Convert.ToBase64String(hash);

            // Set new 2-minute expiry.
            user.EmailOtpExpiry = DateTime.UtcNow.AddMinutes(2);

            // Reset incorrect attempts.
            user.EmailOtpAttempts = 0;

            var updateResult = await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                Message = "Could not generate a new OTP. Please try again.";
                return Page();
            }

            try
            {
                await _emailSender.SendEmailAsync(
                    Email,
                    "Exovia - New Email Verification Code",
                    $"<h2>Exovia Email Verification</h2>" +
                    $"<p>Your new verification code is:</p>" +
                    $"<h1>{otp}</h1>" +
                    $"<p>This code expires in 2 minutes.</p>"
                );
            }
            catch
            {
                user.EmailOtpHash = null;
                user.EmailOtpExpiry = null;
                await _userManager.UpdateAsync(user);

                Message = "Unable to send email. Please try again later.";
                return Page();
            }

            Message = "A new OTP has been sent to your email!";

            await LoadRemainingSecondsAsync();

            return Page();
        }
    }
}
