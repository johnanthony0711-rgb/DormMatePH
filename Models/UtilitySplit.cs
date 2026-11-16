
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DormMatePH.Models
{
    public class UtilitySplit
    {
        public int Id { get; set; }

        [Required]
        public int UtilityBillId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public int DaysPresent { get; set; }

        public int TotalBillingDays { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal ComputedShare { get; set; }

        public bool IsPaid { get; set; } = false;

        public DateTime? PaidAt { get; set; }

        public UtilityBill? UtilityBill { get; set; }

        public User? User { get; set; }
    }
}

