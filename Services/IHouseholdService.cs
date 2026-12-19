using DormMatePH.Models;

namespace DormMatePH.Services
{
    public interface IHouseholdService
    {
        Task<Household> CreateHouseholdAsync(
            string householdName,
            string userId);

        Task<bool> JoinHouseholdAsync(
            string inviteCode,
            string userId);
    }
}




