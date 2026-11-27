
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

            var model = new PresenceTrackerViewModel
            {
                Records = await GetUserRecordsAsync(user.Id)
            };

            return View(model);
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(
            PresenceTrackerViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (user.HouseholdId == null)
                return RedirectToAction("Index", "Household");

            var startDate = model.StartDate.Date;
            var endDate = model.EndDate.Date;

            ValidateDateRange(startDate, endDate);

            if (ModelState.IsValid)
            {
                bool overlaps = await _context.PresenceRecords
                    .AnyAsync(p =>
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
                model.Records = await GetUserRecordsAsync(user.Id);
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

            TempData["SuccessMessage"] =
                "Your absence has been recorded successfully.";

            return RedirectToAction(nameof(Index));
        }

        
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var record = await _context.PresenceRecords
                .FirstOrDefaultAsync(p =>
                    p.Id == id &&
                    p.UserId == user.Id);

            if (record == null)
                return NotFound();

            var model = new PresenceTrackerViewModel
            {
                Id = record.Id,
                StartDate = record.StartDate,
                EndDate = record.EndDate,
                Reason = record.Reason
            };

            return View(model);
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            PresenceTrackerViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (id != model.Id)
                return BadRequest();

            var record = await _context.PresenceRecords
                .FirstOrDefaultAsync(p =>
                    p.Id == id &&
                    p.UserId == user.Id);

            if (record == null)
                return NotFound();

            var startDate = model.StartDate.Date;
            var endDate = model.EndDate.Date;

            ValidateDateRange(startDate, endDate);

            if (ModelState.IsValid)
            {
                bool overlaps = await _context.PresenceRecords
                    .AnyAsync(p =>
                        p.UserId == user.Id &&
                        p.Id != id &&
                        p.StartDate <= endDate &&
                        p.EndDate >= startDate);

                if (overlaps)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "This absence period overlaps with another existing record.");
                }
            }

            if (!ModelState.IsValid)
                return View(model);

            record.StartDate = startDate;
            record.EndDate = endDate;
            record.Reason = string.IsNullOrWhiteSpace(model.Reason)
                ? null
                : model.Reason.Trim();

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Your absence record was updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var record = await _context.PresenceRecords
                .FirstOrDefaultAsync(p =>
                    p.Id == id &&
                    p.UserId == user.Id);

            if (record == null)
                return NotFound();

            _context.PresenceRecords.Remove(record);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Your absence record was deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        
        private void ValidateDateRange(
            DateTime startDate,
            DateTime endDate)
        {
            if (startDate > endDate)
            {
                ModelState.AddModelError(
                    nameof(PresenceTrackerViewModel.EndDate),
                    "The end date must be on or after the start date.");
            }
        }

        
        private async Task<List<PresenceRecord>> GetUserRecordsAsync(
            string userId)
        {
            return await _context.PresenceRecords
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.StartDate)
                .ToListAsync();
        }
    }
}


