
using System.ComponentModel.DataAnnotations;
using DormMatePH.Models;

namespace DormMatePH.ViewModels
{
    public class PresenceTrackerViewModel
    {
        [Required(ErrorMessage = "Please select a start date.")]
        [DataType(DataType.Date)]
        [Display(Name = "Away From")]
        public DateTime StartDate { get; set; } = DateTime.Today;

        [Required(ErrorMessage = "Please select an end date.")]
        [DataType(DataType.Date)]
        [Display(Name = "Away Until")]
        public DateTime EndDate { get; set; } = DateTime.Today;

        [StringLength(250, ErrorMessage = "The reason cannot exceed 250 characters.")]
        [Display(Name = "Reason (Optional)")]
        public string? Reason { get; set; }

        public List<PresenceRecord> Records { get; set; } = new();
    }
}




