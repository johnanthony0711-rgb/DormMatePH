
using System.ComponentModel.DataAnnotations;

namespace DormMatePH.ViewModels
{
    public class VerifyResetOtpViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(6, MinimumLength = 6)]
        [RegularExpression(@"^\d{6}$",
            ErrorMessage = "Enter the 6-digit OTP code.")]
        [Display(Name = "OTP Code")]
        public string Code { get; set; } = string.Empty;
    }
}
