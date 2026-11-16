
using System.ComponentModel.DataAnnotations;

namespace DormMatePH.Models
{
    public class Household
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string HouseholdName { get; set; } = string.Empty;

        [Required]
        [StringLength(12)]
        public string InviteCode { get; set; } = string.Empty;

        [Required]
        public string CreatedByUserId { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public User? CreatedByUser { get; set; }

        public ICollection<User> Members { get; set; }
            = new List<User>();

        public ICollection<UtilityBill> UtilityBills { get; set; }
            = new List<UtilityBill>();

        public ICollection<Chore> Chores { get; set; }
            = new List<Chore>();

        public ICollection<IOUEntry> IOUEntries { get; set; }
            = new List<IOUEntry>();

        public ICollection<ChecklistItem> ChecklistItems { get; set; }
            = new List<ChecklistItem>();
    }
}
