
using DormMatePH.Data;
using DormMatePH.Models;
using DormMatePH.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DormMatePH.Controllers
{
    [Authorize]
    public class IOUController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public IOUController(
            ApplicationDbContext context,
            UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private async Task<User?> GetCurrentUserAsync()
        {
            return await _userManager.GetUserAsync(User);
        }

        private async Task LoadMembersAsync(
            IOUViewModel model, int householdId)
        {
            var members = await _context.Users
                .Where(u => u.HouseholdId == householdId)
                .OrderBy(u => u.FullName)
                .ToListAsync();

            model.HouseholdMembers = members.Select(u =>
                new SelectListItem
                {
                    Value = u.Id,
                    Text = u.FullName
                }).ToList();
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await GetCurrentUserAsync();

            if (user == null)
                return Challenge();

            if (user.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            var entries = await _context.IOUEntries
                .Where(i => i.HouseholdId == user.HouseholdId.Value)
                .Include(i => i.Payer)
                .Include(i => i.Splits)
                    .ThenInclude(s => s.User)
                .OrderByDescending(i => i.ExpenseDate)
                .ToListAsync();

            return View(entries);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var user = await GetCurrentUserAsync();

            if (user?.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            var model = new IOUViewModel();
            await LoadMembersAsync(model, user.HouseholdId.Value);

            // Include the payer in the split by default.
            model.SelectedUserIds.Add(user.Id);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(IOUViewModel model)
        {
            var user = await GetCurrentUserAsync();

            if (user?.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            var householdId = user.HouseholdId.Value;

            model.SelectedUserIds = model.SelectedUserIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct()
                .ToList();

            var validMemberIds = await _context.Users
                .Where(u => u.HouseholdId == householdId)
                .Select(u => u.Id)
                .ToListAsync();

            if (model.SelectedUserIds.Count == 0)
            {
                ModelState.AddModelError(
                    nameof(model.SelectedUserIds),
                    "Select at least one member to share this expense.");
            }
            else if (model.SelectedUserIds.Any(
                id => !validMemberIds.Contains(id)))
            {
                ModelState.AddModelError(
                    nameof(model.SelectedUserIds),
                    "All selected members must belong to your household.");
            }

            if (!ModelState.IsValid)
            {
                await LoadMembersAsync(model, householdId);
                return View(model);
            }

            var entry = new IOUEntry
            {
                HouseholdId = householdId,
                PayerUserId = user.Id,
                ExpenseDescription = model.ExpenseDescription.Trim(),
                TotalAmountPaid = decimal.Round(
                    model.TotalAmountPaid, 2, MidpointRounding.AwayFromZero),
                ExpenseDate = model.ExpenseDate,
                CreatedAt = DateTime.UtcNow
            };

            _context.IOUEntries.Add(entry);
            await _context.SaveChangesAsync();

            // Split in cents to ensure all shares sum exactly to the total.
            long totalCents = decimal.ToInt64(
                entry.TotalAmountPaid * 100m);

            long baseShareCents = totalCents / model.SelectedUserIds.Count;
            long remainderCents = totalCents % model.SelectedUserIds.Count;

            for (int i = 0; i < model.SelectedUserIds.Count; i++)
            {
                long shareCents = baseShareCents;

                // Assign any leftover cents to the first participants.
                if (i < remainderCents)
                    shareCents++;

                var split = new IOUSplit
                {
                    IOUEntryId = entry.Id,
                    UserId = model.SelectedUserIds[i],
                    SplitAmount = shareCents / 100m,
                    SettlementStatus = "Unsettled",
                    SettledAt = null
                };

                _context.IOUSplits.Add(split);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Shared expense recorded and split successfully.";

            return RedirectToAction(nameof(Details), new { id = entry.Id });
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var user = await GetCurrentUserAsync();

            if (user?.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            var entry = await _context.IOUEntries
                .Where(i =>
                    i.Id == id &&
                    i.HouseholdId == user.HouseholdId.Value)
                .Include(i => i.Payer)
                .Include(i => i.Splits)
                    .ThenInclude(s => s.User)
                .FirstOrDefaultAsync();

            if (entry == null)
                return NotFound();

            return View(entry);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleSettlement(int splitId)
        {
            var user = await GetCurrentUserAsync();

            if (user?.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            var split = await _context.IOUSplits
                .Include(s => s.IOUEntry)
                .FirstOrDefaultAsync(s =>
                    s.Id == splitId &&
                    s.UserId == user.Id &&
                    s.IOUEntry != null &&
                    s.IOUEntry.HouseholdId == user.HouseholdId.Value);

            if (split == null)
                return NotFound();

            if (split.SettlementStatus == "Settled")
            {
                split.SettlementStatus = "Unsettled";
                split.SettledAt = null;
            }
            else
            {
                split.SettlementStatus = "Settled";
                split.SettledAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                split.SettlementStatus == "Settled"
                    ? "Your share was marked as settled."
                    : "Your share was marked as unsettled.";

            return RedirectToAction(nameof(Details),
                new { id = split.IOUEntryId });
        }
    }
}
