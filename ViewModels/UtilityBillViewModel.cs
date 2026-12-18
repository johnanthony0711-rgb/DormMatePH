
using System.ComponentModel.DataAnnotations;
using DormMatePH.Models;

namespace DormMatePH.ViewModels
{
    public class UtilityBillViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please select a utility type.")]
        [Display(Name = "Utility Type")]
        public string UtilityType { get; set; } = string.Empty;

        [Required]
        [Range(typeof(decimal), "0.01", "9999999999999999.99",
            ErrorMessage = "Enter a valid bill amount greater than zero.")]
        [Display(Name = "Total Amount (₱)")]
        public decimal TotalAmount { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Billing Start Date")]
        public DateTime BillingStartDate { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Billing End Date")]
        public DateTime BillingEndDate { get; set; }

        public List<UtilityBill> Bills { get; set; }
            = new List<UtilityBill>();
    }
}
