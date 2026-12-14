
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
    public class MaintenanceController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public MaintenanceController(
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

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await GetCurrentUserAsync();

            if (user == null)
                return Challenge();

            if (user.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            var reports = await _context.MaintenanceReports
                .Where(r => r.HouseholdId == user.HouseholdId)
                .Include(r => r.ReportedByUser)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new MaintenanceReportViewModel
                {
                    Id = r.Id,
                    Title = r.Title,
                    Description = r.Description,
                    Location = r.Location,
                    Priority = r.Priority,
                    Status = r.Status,
                    CreatedAt = r.CreatedAt,
                    CompletedAt = r.CompletedAt,
                    ReportedByUserId = r.ReportedByUserId,
                    ReportedByName =
                        r.ReportedByUser != null
                            ? r.ReportedByUser.FullName
                            : "Unknown"
                })
                .ToListAsync();

            return View(reports);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var user = await GetCurrentUserAsync();

            if (user == null)
                return Challenge();

            if (user.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            return View(new MaintenanceReportViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            MaintenanceReportViewModel model)
        {
            var user = await GetCurrentUserAsync();

            if (user == null)
                return Challenge();

            if (user.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            if (!Enum.IsDefined(typeof(MaintenancePriority), model.Priority))
            {
                ModelState.AddModelError(
                    nameof(model.Priority),
                    "Please select a valid priority.");
            }

            if (!ModelState.IsValid)
                return View(model);

            var report = new MaintenanceReport
            {
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                Location = model.Location?.Trim(),
                Priority = model.Priority,
                Status = MaintenanceStatus.Open,
                CreatedAt = DateTime.UtcNow,
                ReportedByUserId = user.Id,
                HouseholdId = user.HouseholdId.Value
            };

            _context.MaintenanceReports.Add(report);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Maintenance report added successfully!";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var user = await GetCurrentUserAsync();

            if (user?.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            var report = await _context.MaintenanceReports
                .Include(r => r.ReportedByUser)
                .Where(r => r.Id == id &&
                            r.HouseholdId == user.HouseholdId)
                .FirstOrDefaultAsync();

            if (report == null)
                return NotFound();

            var model = new MaintenanceReportViewModel
            {
                Id = report.Id,
                Title = report.Title,
                Description = report.Description,
                Location = report.Location,
                Priority = report.Priority,
                Status = report.Status,
                CreatedAt = report.CreatedAt,
                CompletedAt = report.CompletedAt,
                ReportedByUserId = report.ReportedByUserId,
                ReportedByName =
                    report.ReportedByUser?.FullName ?? "Unknown"
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var user = await GetCurrentUserAsync();

            if (user?.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            var report = await _context.MaintenanceReports
                .Where(r => r.Id == id &&
                            r.HouseholdId == user.HouseholdId &&
                            r.ReportedByUserId == user.Id)
                .FirstOrDefaultAsync();

            if (report == null)
                return NotFound();

            var model = new MaintenanceReportViewModel
            {
                Id = report.Id,
                Title = report.Title,
                Description = report.Description,
                Location = report.Location,
                Priority = report.Priority,
                Status = report.Status
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            MaintenanceReportViewModel model)
        {
            var user = await GetCurrentUserAsync();

            if (user?.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            if (id != model.Id)
                return BadRequest();

            if (!Enum.IsDefined(typeof(MaintenancePriority), model.Priority))
            {
                ModelState.AddModelError(
                    nameof(model.Priority),
                    "Please select a valid priority.");
            }

            if (!Enum.IsDefined(typeof(MaintenanceStatus), model.Status))
            {
                ModelState.AddModelError(
                    nameof(model.Status),
                    "Please select a valid status.");
            }

            if (!ModelState.IsValid)
                return View(model);

            var report = await _context.MaintenanceReports
                .Where(r => r.Id == id &&
                            r.HouseholdId == user.HouseholdId &&
                            r.ReportedByUserId == user.Id)
                .FirstOrDefaultAsync();

            if (report == null)
                return NotFound();

            report.Title = model.Title.Trim();
            report.Description = model.Description.Trim();
            report.Location = model.Location?.Trim();
            report.Priority = model.Priority;
            report.Status = model.Status;

            report.CompletedAt =
                model.Status == MaintenanceStatus.Completed
                    ? DateTime.UtcNow
                    : null;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Maintenance report updated successfully!";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkCompleted(int id)
        {
            var user = await GetCurrentUserAsync();

            if (user?.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            var report = await _context.MaintenanceReports
                .Where(r => r.Id == id &&
                            r.HouseholdId == user.HouseholdId)
                .FirstOrDefaultAsync();

            if (report == null)
                return NotFound();

            report.Status = MaintenanceStatus.Completed;
            report.CompletedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Maintenance issue marked as completed.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await GetCurrentUserAsync();

            if (user?.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            var report = await _context.MaintenanceReports
                .Where(r => r.Id == id &&
                            r.HouseholdId == user.HouseholdId &&
                            r.ReportedByUserId == user.Id)
                .FirstOrDefaultAsync();

            if (report == null)
                return NotFound();

            _context.MaintenanceReports.Remove(report);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Maintenance report deleted.";

            return RedirectToAction(nameof(Index));
        }
    }
}
