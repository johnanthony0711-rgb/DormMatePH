using DormMatePH.Models;

namespace DormMatePH.ViewModels
{
    public class DashboardViewModel
    {
        public bool IsAuthenticated { get; set; }
        public bool HasHousehold { get; set; }

        public string? FullName { get; set; }
        public string? HouseholdName { get; set; }

        public int HouseholdMemberCount { get; set; }

        // Presence Tracker
        public int RecentAbsenceCount { get; set; }
        public List<PresenceRecord> RecentAbsences { get; set; } = new();

        // Utility Bills
        public List<UtilityBill> UtilityBills { get; set; } = new();
        public decimal TotalUtilityBillAmount { get; set; }
        public decimal TotalUtilityCollected { get; set; }
        public decimal TotalUtilityOutstanding { get; set; }

        // Chores
        public int PendingChoreCount { get; set; }
        public int CompletedChoreCount { get; set; }
        public List<ChoreAssignment> MyChoreAssignments { get; set; } = new();

        // IOUs
        public decimal MyUnsettledIOUAmount { get; set; }
        public int UnsettledIOUCount { get; set; }
    }
}
