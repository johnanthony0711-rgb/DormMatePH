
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
        public async Task<IActionResult> Index(int? year, int? month)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (user.HouseholdId == null)
                return RedirectToAction("Index", "Household");

            int selectedYear = year ?? DateTime.Today.Year;
            int selectedMonth = month ?? DateTime.Today.Month;

            if (selectedYear < 1900 || selectedYear > 9998)
                selectedYear = DateTime.Today.Year;

            if (selectedMonth < 1 || selectedMonth > 12)
                selectedMonth = DateTime.Today.Month;

            var records = await GetUserRecordsAsync(user.Id);
            var householdCalendarRecords =
                await GetHouseholdCalendarRecordsAsync(
                    user.HouseholdId.Value,
                    selectedYear,
                    selectedMonth);

            var model = new PresenceTrackerViewModel
            {
                Year = selectedYear,
                Month = selectedMonth,
                MonthLabel = new DateTime(
                    selectedYear, selectedMonth, 1
                ).ToString("MMMM yyyy"),
                Records = records
            };

            model.CalendarWeeks = BuildCalendar(
                selectedYear,
                selectedMonth,
                householdCalendarRecords
            );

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

            if (model.StartDate == DateTime.MinValue ||
                model.EndDate == DateTime.MinValue)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Please enter both absence dates.");
            }

            if (model.StartDate != DateTime.MinValue &&
                model.EndDate != DateTime.MinValue)
            {
                ValidateDateRange(
                    model.StartDate.Date,
                    model.EndDate.Date
                );
            }

            if (ModelState.IsValid)
            {
                DateTime startDate = model.StartDate.Date;
                DateTime endDate = model.EndDate.Date;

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
                model.Year = model.StartDate == DateTime.MinValue
                    ? DateTime.Today.Year
                    : model.StartDate.Year;

                model.Month = model.StartDate == DateTime.MinValue
                    ? DateTime.Today.Month
                    : model.StartDate.Month;

                model.Records = await GetUserRecordsAsync(user.Id);
                model.MonthLabel = new DateTime(
                    model.Year, model.Month, 1
                ).ToString("MMMM yyyy");
                var householdCalendarRecords =
                    await GetHouseholdCalendarRecordsAsync(
                        user.HouseholdId.Value,
                        model.Year,
                        model.Month);

                model.CalendarWeeks = BuildCalendar(
                    model.Year,
                    model.Month,
                    householdCalendarRecords
                );

                return View(model);
            }

            var record = new PresenceRecord
            {
                UserId = user.Id,
                StartDate = model.StartDate.Date,
                EndDate = model.EndDate.Date,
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

            if (model.StartDate == DateTime.MinValue ||
                model.EndDate == DateTime.MinValue)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Please enter both absence dates.");
            }
            else
            {
                ValidateDateRange(
                    model.StartDate.Date,
                    model.EndDate.Date
                );
            }

            if (ModelState.IsValid)
            {
                bool overlaps = await _context.PresenceRecords
                    .AnyAsync(p =>
                        p.UserId == user.Id &&
                        p.Id != id &&
                        p.StartDate <= model.EndDate.Date &&
                        p.EndDate >= model.StartDate.Date);

                if (overlaps)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "This absence period overlaps with another existing record.");
                }
            }

            if (!ModelState.IsValid)
                return View(model);

            record.StartDate = model.StartDate.Date;
            record.EndDate = model.EndDate.Date;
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

        private async Task<List<PresenceRecord>>
            GetHouseholdCalendarRecordsAsync(
                int householdId,
                int year,
                int month)
        {
            var firstDay = new DateTime(year, month, 1);
            int offset = ((int)firstDay.DayOfWeek + 6) % 7;
            var calendarStart = firstDay.AddDays(-offset);
            var calendarEnd = calendarStart.AddDays(41);

            return await _context.PresenceRecords
                .Where(record =>
                    record.User != null &&
                    record.User.HouseholdId == householdId &&
                    record.StartDate <= calendarEnd &&
                    record.EndDate >= calendarStart)
                .Include(record => record.User)
                .ToListAsync();
        }

        private static List<List<PresenceCalendarDayViewModel>>
            BuildCalendar(
                int year,
                int month,
                List<PresenceRecord> records)
        {
            var firstDay = new DateTime(year, month, 1);

            // Monday-first calendar
            int offset = ((int)firstDay.DayOfWeek + 6) % 7;

            var calendarStart = firstDay.AddDays(-offset);
            var weeks =
                new List<List<PresenceCalendarDayViewModel>>();

            DateTime today = DateTime.Today;

            for (int week = 0; week < 6; week++)
            {
                var days =
                    new List<PresenceCalendarDayViewModel>();

                for (int day = 0; day < 7; day++)
                {
                    DateTime currentDate =
                        calendarStart.AddDays((week * 7) + day);

                    var awayMemberNames = records
                        .Where(record =>
                            currentDate.Date >= record.StartDate.Date &&
                            currentDate.Date <= record.EndDate.Date)
                        .Select(record => record.User?.FullName)
                        .Where(name => !string.IsNullOrWhiteSpace(name))
                        .Select(name => name!)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(name => name)
                        .ToList();

                    days.Add(new PresenceCalendarDayViewModel
                    {
                        Date = currentDate,
                        IsCurrentMonth = currentDate.Month == month,
                        IsToday = currentDate.Date == today,
                        AwayMemberNames = awayMemberNames
                    });
                }

                weeks.Add(days);
            }

            return weeks;
        }
    }
}


