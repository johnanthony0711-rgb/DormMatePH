
using DormMatePH.Data;
using DormMatePH.Models;
using DormMatePH.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DormMatePH.Controllers
{
    [Authorize]
    public class UtilityController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        private static readonly string[] AllowedUtilityTypes =
        {
            "Electricity",
            "Water",
            "WiFi"
        };

        public UtilityController(
            ApplicationDbContext context,
            UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (user.HouseholdId == null)
                return RedirectToAction("Index", "Household");

            var bills = await _context.UtilityBills
                .Where(b => b.HouseholdId == user.HouseholdId.Value)
                .OrderByDescending(b => b.BillingEndDate)
                .ToListAsync();

            var model = new UtilityBillViewModel
            {
                Bills = bills
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (user.HouseholdId == null)
                return RedirectToAction("Index", "Household");

            var model = new UtilityBillViewModel
            {
                BillingStartDate = DateTime.Today,
                BillingEndDate = DateTime.Today
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            UtilityBillViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (user.HouseholdId == null)
                return RedirectToAction("Index", "Household");

            if (!AllowedUtilityTypes.Contains(
                model.UtilityType,
                StringComparer.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(
                    nameof(model.UtilityType),
                    "Select Electricity, Water, or WiFi.");
            }

            if (model.BillingStartDate != DateTime.MinValue &&
                model.BillingEndDate != DateTime.MinValue &&
                model.BillingEndDate.Date < model.BillingStartDate.Date)
            {
                ModelState.AddModelError(
                    nameof(model.BillingEndDate),
                    "The billing end date must be on or after the start date.");
            }

            if (!ModelState.IsValid)
                return View(model);

            // Save only a normalized allowed value.
            string normalizedType = AllowedUtilityTypes.First(
                x => x.Equals(
                    model.UtilityType,
                    StringComparison.OrdinalIgnoreCase));

            var bill = new UtilityBill
            {
                HouseholdId = user.HouseholdId.Value,
                UtilityType = normalizedType,
                TotalAmount = model.TotalAmount,
                BillingStartDate = model.BillingStartDate.Date,
                BillingEndDate = model.BillingEndDate.Date,
                CreatedAt = DateTime.UtcNow
            };

            _context.UtilityBills.Add(bill);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Utility bill created successfully.";

            return RedirectToAction(nameof(Details), new { id = bill.Id });
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (user.HouseholdId == null)
                return RedirectToAction("Index", "Household");

            var bill = await _context.UtilityBills
                .Include(b => b.UtilitySplits)
                    .ThenInclude(s => s.User)
                .FirstOrDefaultAsync(b =>
                    b.Id == id &&
                    b.HouseholdId == user.HouseholdId.Value);

            if (bill == null)
                return NotFound();
            ViewBag.CurrentUserId = user.Id;

            return View(bill);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CalculateSplits(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (user.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            var bill = await _context.UtilityBills
                .Include(b => b.UtilitySplits)
                .FirstOrDefaultAsync(b =>
                    b.Id == id &&
                    b.HouseholdId == user.HouseholdId.Value);

            if (bill == null)
                return NotFound();

            if (bill.BillingEndDate.Date < bill.BillingStartDate.Date)
            {
                TempData["ErrorMessage"] =
                    "The billing period is invalid.";

                return RedirectToAction(nameof(Details), new { id });
            }

            if (bill.UtilitySplits.Any(s => s.IsPaid))
            {
                TempData["ErrorMessage"] =
                    "Shares cannot be recalculated after a payment has been recorded.";

                return RedirectToAction(nameof(Details), new { id });
            }

            var startDate = bill.BillingStartDate.Date;
            var endDate = bill.BillingEndDate.Date;

            int billingDays = (endDate - startDate).Days + 1;

            var members = await _context.Users
                .Where(u => u.HouseholdId == bill.HouseholdId)
                .OrderBy(u => u.Id)
                .ToListAsync();

            if (members.Count == 0)
            {
                TempData["ErrorMessage"] =
                    "No household members were found.";

                return RedirectToAction(nameof(Details), new { id });
            }

            var memberIds = members.Select(m => m.Id).ToList();

            var absenceRecords = await _context.PresenceRecords
                .Where(p =>
                    memberIds.Contains(p.UserId) &&
                    p.StartDate.Date <= endDate &&
                    p.EndDate.Date >= startDate)
                .ToListAsync();

            var memberDays = new List<(User Member, int DaysPresent)>();

            foreach (var member in members)
            {
                int daysAbsent = 0;

                var memberAbsences = absenceRecords
                    .Where(p => p.UserId == member.Id);

                foreach (var absence in memberAbsences)
                {
                    var absenceStart = absence.StartDate.Date < startDate
                        ? startDate
                        : absence.StartDate.Date;

                    var absenceEnd = absence.EndDate.Date > endDate
                        ? endDate
                        : absence.EndDate.Date;

                    if (absenceEnd >= absenceStart)
                    {
                        daysAbsent += (absenceEnd - absenceStart).Days + 1;
                    }
                }

                int daysPresent = billingDays - daysAbsent;

                daysPresent = Math.Max(0, daysPresent);

                memberDays.Add((member, daysPresent));
            }

            int totalHousemateDays = memberDays.Sum(m => m.DaysPresent);

            if (totalHousemateDays <= 0)
            {
                TempData["ErrorMessage"] =
                    "No housemate-days were recorded during this billing period. Shares cannot be calculated.";

                return RedirectToAction(nameof(Details), new { id });
            }

            // Replace any previous unpaid calculated shares.
            _context.UtilitySplits.RemoveRange(bill.UtilitySplits);

            decimal remainingAmount = bill.TotalAmount;

            for (int i = 0; i < memberDays.Count; i++)
            {
                var member = memberDays[i];

                decimal share;

                if (i == memberDays.Count - 1)
                {
                    // Assign the remaining amount to eliminate rounding differences.
                    share = remainingAmount;
                }
                else
                {
                    share = Math.Round(
                        bill.TotalAmount * member.DaysPresent /
                        totalHousemateDays,
                        2,
                        MidpointRounding.AwayFromZero);

                    remainingAmount -= share;
                }

                var split = new UtilitySplit
                {
                    UtilityBillId = bill.Id,
                    UserId = member.Member.Id,
                    DaysPresent = member.DaysPresent,
                    TotalBillingDays = billingDays,
                    ComputedShare = share,
                    IsPaid = false,
                    PaidAt = null
                };

                _context.UtilitySplits.Add(split);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Utility shares were calculated successfully.";

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsPaid(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (user.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            var split = await _context.UtilitySplits
                .Include(s => s.UtilityBill)
                .FirstOrDefaultAsync(s =>
                    s.Id == id &&
                    s.UtilityBill != null &&
                    s.UtilityBill.HouseholdId == user.HouseholdId.Value &&
                    s.UserId == user.Id);

            if (split == null)
                return NotFound();

            if (split.IsPaid)
            {
                TempData["ErrorMessage"] = "This utility share is already marked as paid.";
                return RedirectToAction(nameof(Details), new { id = split.UtilityBillId });
            }

            split.IsPaid = true;
            split.PaidAt = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Your utility payment has been recorded.";

            return RedirectToAction(nameof(Details), new { id = split.UtilityBillId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsPending(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (user.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            var split = await _context.UtilitySplits
                .Include(s => s.UtilityBill)
                .FirstOrDefaultAsync(s =>
                    s.Id == id &&
                    s.UtilityBill != null &&
                    s.UtilityBill.HouseholdId == user.HouseholdId.Value &&
                    s.UserId == user.Id);

            if (split == null)
                return NotFound();

            split.IsPaid = false;
            split.PaidAt = null;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Your utility payment has been marked as pending.";

            return RedirectToAction(nameof(Details), new { id = split.UtilityBillId });
        }

    }

}






