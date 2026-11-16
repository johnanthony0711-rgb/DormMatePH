
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DormMatePH.Models
{
    public class IOUSplit
    {
        public int Id { get; set; }

        [Required]
        public int IOUEntryId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal SplitAmount { get; set; }

        [Required]
        [StringLength(20)]
        public string SettlementStatus { get; set; } = "Unsettled";

        public DateTime? SettledAt { get; set; }

        public IOUEntry? IOUEntry { get; set; }

        public User? User { get; set; }
    }
}

