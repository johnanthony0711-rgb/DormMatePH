using DormMatePH.Data;
using DormMatePH.Models;
using DormMatePH.Services;
using DormMatePH.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace DormMatePH.Controllers
{
    [Authorize]
    public class HouseholdController : Controller
    {
        private readonly IHouseholdService _householdService;
        private readonly UserManager<User> _userManager;
        private readonly ApplicationDbContext _context;

        public HouseholdController(
            IHouseholdService householdService,
            UserManager<User> userManager,
            ApplicationDbContext context)
        {
            _householdService = householdService;
            _userManager = userManager;
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user?.HouseholdId != null)
                return RedirectToAction(nameof(Index));

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            CreateHouseholdViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var userId = _userManager.GetUserId(User);

            if (userId == null)
                return Challenge();

            try
            {
                await _householdService.CreateHouseholdAsync(
                    model.HouseholdName,
                    userId);

                TempData["SuccessMessage"] =
                    "Household created successfully!";

                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(model);
            }
        }


        [HttpGet]
        public async Task<IActionResult> Join()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            // Allow members who already belong to a household
            // to access the Join Another Household page.
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Join(
            JoinHouseholdViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var userId = _userManager.GetUserId(User);

            if (userId == null)
                return Challenge();

            try
            {
                bool joined =
                    await _householdService.JoinHouseholdAsync(
                        model.InviteCode,
                        userId);

                if (!joined)
                {
                    ModelState.AddModelError(
                        nameof(model.InviteCode),
                        "Invalid invitation code. Please check and try again.");

                    return View(model);
                }

                TempData["SuccessMessage"] =
                    "You successfully joined the household!";

                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (user.HouseholdId == null)
                return RedirectToAction(nameof(Create));

            var household = await _context.Households
                .Include(h => h.Members)
                .Include(h => h.CreatedByUser)
                .FirstOrDefaultAsync(
                    h => h.Id == user.HouseholdId.Value);

            if (household == null)
                return NotFound();

            var model = new HouseholdDetailsViewModel
            {
                HouseholdId = household.Id,
                HouseholdName = household.HouseholdName,
                InviteCode = household.InviteCode,
                CreatedAt = household.CreatedAt,
                CreatedByName =
                    household.CreatedByUser?.FullName ?? "Unknown",
                IsHouseholdCreator = household.CreatedByUserId == user.Id,
                Members = household.Members
                    .OrderBy(m => m.FullName)
                    .ToList()
            };

            ViewBag.CurrentUserId = user.Id;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegenerateInviteCode()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (user.HouseholdId == null)
                return RedirectToAction(nameof(Create));

            var household = await _context.Households
                .FirstOrDefaultAsync(
                    h => h.Id == user.HouseholdId.Value);

            if (household == null)
                return NotFound();

            // Only the household creator may regenerate the code.
            if (household.CreatedByUserId != user.Id)
            {
                TempData["ErrorMessage"] =
                    "Only the household creator can regenerate the invitation code.";

                return RedirectToAction(nameof(Index));
            }

            household.InviteCode =
                Convert.ToHexString(RandomNumberGenerator.GetBytes(5));

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "A new invitation code has been generated.";

            return RedirectToAction(nameof(Index));
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LeaveHousehold()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (user.HouseholdId == null)
            {
                TempData["ErrorMessage"] =
                    "You are not currently a member of any household.";

                return RedirectToAction("Index", "Home");
            }

            var household = await _context.Households
                .Include(h => h.Members)
                .FirstOrDefaultAsync(
                    h => h.Id == user.HouseholdId.Value);

            if (household == null)
            {
                user.HouseholdId = null;
                user.Household = null;

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "You have left your household.";

                return RedirectToAction("Index", "Home");
            }

            // Find another member who can become the new creator
            // if the current creator is leaving.
            var remainingMembers = household.Members
                .Where(m => m.Id != user.Id)
                .ToList();

            if (household.CreatedByUserId == user.Id &&
                remainingMembers.Any())
            {
                var newCreator = remainingMembers
                    .OrderBy(m => m.CreatedAt)
                    .First();

                household.CreatedByUserId = newCreator.Id;
            }

            // Remove the current user's household membership.
            user.HouseholdId = null;
            user.Household = null;

            // Preserve household data, bills, chores, IOUs,
            // invite code, and existing records.
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "You have successfully left your household. Your account is still active.";

            return RedirectToAction("Index", "Home");
        }

    }


}