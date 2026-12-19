using DormMatePH.Models;

namespace DormMatePH.ViewModels
{
    public class HouseholdDetailsViewModel
    {
        public int HouseholdId { get; set; }

        public string HouseholdName { get; set; } = string.Empty;

        public string InviteCode { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public string CreatedByName { get; set; } = string.Empty;

        public bool IsHouseholdCreator { get; set; } 

        public List<User> Members { get; set; } = new();
    }
}