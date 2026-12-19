
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DormMatePH.ViewModels
{
    public class ChoreViewModel
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Chore Name")]
        public string ChoreName { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Description { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Due Date")]
        public DateTime DueDate { get; set; } = DateTime.Today;

        [Display(Name = "Assign To")]
        public string? AssignedUserId { get; set; }

        public List<SelectListItem> HouseholdMembers { get; set; }
            = new List<SelectListItem>();
    }
}
