
using System.ComponentModel.DataAnnotations;

namespace DormMatePH.Models
{
    public class ChecklistItem
    {
        public int Id { get; set; }

        [Required]
        public int HouseholdId { get; set; }

        [Required]
        [StringLength(150)]
        public string ItemName { get; set; } = string.Empty;

        public DateTime ChecklistDate { get; set; }

        public bool IsCompleted { get; set; } = false;

        public DateTime? CompletedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Household? Household { get; set; }
    }
}

