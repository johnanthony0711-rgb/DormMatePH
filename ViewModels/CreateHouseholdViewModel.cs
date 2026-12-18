using System.ComponentModel.DataAnnotations;

namespace DormMatePH.ViewModels
{
    public class CreateHouseholdViewModel
    {
        [Required(ErrorMessage = "Household name is required.")]
        [StringLength(100, MinimumLength = 3)]
        [Display(Name = "Household Name")]
        public string HouseholdName { get; set; } = string.Empty;
    }
}


