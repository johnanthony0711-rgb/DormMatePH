
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DormMatePH.Models
{
    public class IOUEntry
    {
        public int Id { get; set; }

        [Required]
        public int HouseholdId { get; set; }

        [Required]
        public string PayerUserId { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string ExpenseDescription { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmountPaid { get; set; }

        public DateTime ExpenseDate { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Household? Household { get; set; }

        public User? Payer { get; set; }

        public ICollection<IOUSplit> Splits { get; set; }
            = new List<IOUSplit>();
    }
}

