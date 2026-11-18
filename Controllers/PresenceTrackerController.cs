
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
    public class PresenceTrackerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public PresenceTrackerController(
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

            var viewModel = new PresenceTrackerViewModel
            {
                Records = await _context.PresenceRecords
                    .Where(p => p.UserId == user.Id)
                    .OrderByDescending(p => p.StartDate)
                    .ToListAsync()
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(PresenceTrackerViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (user.HouseholdId == null)
                return RedirectToAction("Index", "Household");

            var startDate = model.StartDate.Date;
            var endDate = model.EndDate.Date;

            if (startDate > endDate)
            {
                ModelState.AddModelError(
                    nameof(model.EndDate),
                    "The end date must be on or after the start date.");
            }

            if (ModelState.IsValid)
            {
                bool overlaps = await _context.PresenceRecords.AnyAsync(p =>
                    p.UserId == user.Id &&
                    p.StartDate <= endDate &&
                    p.EndDate >= startDate);

                if (overlaps)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "This absence period overlaps with an existing record.");
                }
            }

            if (!ModelState.IsValid)
            {
                model.Records = await _context.PresenceRecords
                    .Where(p => p.UserId == user.Id)
                    .OrderByDescending(p => p.StartDate)
                    .ToListAsync();

                return View(model);
            }

            var record = new PresenceRecord
            {
                UserId = user.Id,
                StartDate = startDate,
                EndDate = endDate,
                Reason = string.IsNullOrWhiteSpace(model.Reason)
                    ? null
                    : model.Reason.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            _context.PresenceRecords.Add(record);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Your absence period was recorded successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
