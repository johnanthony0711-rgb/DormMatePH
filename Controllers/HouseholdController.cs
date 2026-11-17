using DormMatePH.Services;
using DormMatePH.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DormMatePH.Controllers
{
    [Authorize]
    public class HouseholdController : Controller
    {
        private readonly IHouseholdService _householdService;
        private readonly UserManager<Models.User> _userManager;

        public HouseholdController(
            IHouseholdService householdService,
            UserManager<Models.User> userManager)
        {
            _householdService = householdService;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user?.HouseholdId != null)
            {
                return RedirectToAction(nameof(Index));
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            CreateHouseholdViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Challenge();
            }

            try
            {
                var household =
                    await _householdService.CreateHouseholdAsync(
                        model.HouseholdName,
                        userId);

                TempData["SuccessMessage"] =
                    "Household created successfully!";

                TempData["InviteCode"] = household.InviteCode;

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

            if (user?.HouseholdId != null)
            {
                return RedirectToAction(nameof(Index));
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Join(
            JoinHouseholdViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Challenge();
            }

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
                        "Invalid InviteCode. Please check and try again.");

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
            {
                return Challenge();
            }

            if (user.HouseholdId == null)
            {
                return RedirectToAction(nameof(Create));
            }

            return View();
        }
    }
}




