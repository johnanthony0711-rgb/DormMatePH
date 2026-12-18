
using System.ComponentModel.DataAnnotations;

namespace DormMatePH.Models
{
    public class Chore
    {
        public int Id { get; set; }

        [Required]
        public int HouseholdId { get; set; }

        [Required]
        [StringLength(100)]
        public string ChoreName { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Description { get; set; }

        public DateTime DueDate { get; set; }

        [Required]
        [StringLength(20)]
        public string TaskStatus { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Household? Household { get; set; }

        public ICollection<ChoreAssignment> Assignments { get; set; }
            = new List<ChoreAssignment>();
    }
}
