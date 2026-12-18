using System.ComponentModel.DataAnnotations;

namespace DormMatePH.ViewModels
{
    public class JoinHouseholdViewModel
    {
        [Required(ErrorMessage = "Invite code is required.")]
        [StringLength(20)]
        [Display(Name = "Invite Code")]
        public string InviteCode { get; set; } = string.Empty;
    }
}


