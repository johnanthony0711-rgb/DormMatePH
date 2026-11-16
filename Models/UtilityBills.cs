
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DormMatePH.Models
{
    public class UtilityBill
    {
        public int Id { get; set; }

        [Required]
        public int HouseholdId { get; set; }

        [Required]
        [StringLength(20)]
        public string UtilityType { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        [Range(typeof(decimal), "0.01", "9999999999999999.99")]
        public decimal TotalAmount { get; set; }

        [Required]
        public DateTime BillingStartDate { get; set; }

        [Required]
        public DateTime BillingEndDate { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Household? Household { get; set; }

        public ICollection<UtilitySplit> UtilitySplits { get; set; }
            = new List<UtilitySplit>();
    }
}

