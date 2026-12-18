
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace DormMatePH.Models
{
    public class User : IdentityUser
    {
        [Required]
        [StringLength(120)]
        public string FullName { get; set; } = string.Empty;

        public int? HouseholdId { get; set; }

        public Household? Household { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<UtilitySplit> UtilitySplits { get; set; }
            = new List<UtilitySplit>();

        public ICollection<ChoreAssignment> ChoreAssignments { get; set; }
            = new List<ChoreAssignment>();
    }
}