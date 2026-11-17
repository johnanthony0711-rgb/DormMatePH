using System.Security.Cryptography;
using DormMatePH.Data;
using DormMatePH.Models;
using Microsoft.EntityFrameworkCore;

namespace DormMatePH.Services
{
    public class HouseholdService : IHouseholdService
    {
        private readonly ApplicationDbContext _context;

        public HouseholdService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Household> CreateHouseholdAsync(
            string householdName,
            string userId)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                throw new InvalidOperationException(
                    "User account not found.");
            }

            if (user.HouseholdId != null)
            {
                throw new InvalidOperationException(
                    "You already belong to a household.");
            }

            var household = new Household
            {
                HouseholdName = householdName.Trim(),
                CreatedByUserId = userId,
                InviteCode = await GenerateUniqueInviteCodeAsync()
            };

            _context.Households.Add(household);

            user.Household = household;

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return household;
        }

        public async Task<bool> JoinHouseholdAsync(
            string inviteCode,
            string userId)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                throw new InvalidOperationException(
                    "User account not found.");
            }

            if (user.HouseholdId != null)
            {
                throw new InvalidOperationException(
                    "You already belong to a household.");
            }

            var normalizedCode = inviteCode.Trim().ToUpperInvariant();

            var household = await _context.Households
                .FirstOrDefaultAsync(h =>
                    h.InviteCode == normalizedCode);

            if (household == null)
            {
                return false;
            }

            user.HouseholdId = household.Id;

            await _context.SaveChangesAsync();

            return true;
        }

        private async Task<string> GenerateUniqueInviteCodeAsync()
        {
            const string characters =
                "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

            for (int attempt = 0; attempt < 10; attempt++)
            {
                var randomBytes = RandomNumberGenerator.GetBytes(10);

                var code = new string(
                    randomBytes.Select(b =>
                        characters[b % characters.Length]).ToArray());

                bool exists = await _context.Households
                    .AnyAsync(h => h.InviteCode == code);

                if (!exists)
                {
                    return code;
                }
            }

            throw new InvalidOperationException(
                "Unable to generate a unique invite code. Please try again.");
        }
    }
}




