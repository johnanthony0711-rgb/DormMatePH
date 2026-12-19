
using System.ComponentModel.DataAnnotations;

namespace DormMatePH.ViewModels
{
    public class ResendConfirmationViewModel
    {
        [Required]
        [EmailAddress]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;
    }
}
