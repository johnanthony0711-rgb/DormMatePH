
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DormMatePH.ViewModels
{
    public class IOUViewModel
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        [Display(Name = "Expense Description")]
        public string ExpenseDescription { get; set; } = string.Empty;

        [Required]
        [Range(typeof(decimal), "0.01", "9999999999999999.99")]
        [Display(Name = "Total Amount (₱)")]
        public decimal TotalAmountPaid { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Expense Date")]
        public DateTime ExpenseDate { get; set; } = DateTime.Today;

        [Display(Name = "Members Sharing This Expense")]
        public List<string> SelectedUserIds { get; set; }
            = new List<string>();

        public List<SelectListItem> HouseholdMembers { get; set; }
            = new List<SelectListItem>();
    }
}
