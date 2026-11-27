
using DormMatePH.Models;

namespace DormMatePH.ViewModels
{
    public class DashboardViewModel
    {
        public bool IsAuthenticated { get; set; }

        public bool HasHousehold { get; set; }

        public string? FullName { get; set; }

        public string? HouseholdName { get; set; }

        public int RecentAbsenceCount { get; set; }

        public List<PresenceRecord> RecentAbsences { get; set; } = new();
    }
}




