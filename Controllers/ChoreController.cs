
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
    public class ChoreController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public ChoreController(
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

        private async Task LoadMembersAsync(ChoreViewModel model, int householdId)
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

            int householdId = user.HouseholdId.Value;

            var chores = await _context.Chores
                .Where(c => c.HouseholdId == householdId)
                .Include(c => c.Assignments)
                    .ThenInclude(a => a.User)
                .OrderBy(c => c.DueDate)
                .ToListAsync();

            return View(chores);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var user = await GetCurrentUserAsync();

            if (user?.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            var model = new ChoreViewModel();
            await LoadMembersAsync(model, user.HouseholdId.Value);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ChoreViewModel model)
        {
            var user = await GetCurrentUserAsync();

            if (user?.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            if (!ModelState.IsValid)
            {
                await LoadMembersAsync(model, user.HouseholdId.Value);
                return View(model);
            }

            if (!await IsHouseholdMemberAsync(
                model.AssignedUserId, user.HouseholdId.Value))
            {
                ModelState.AddModelError(
                    nameof(model.AssignedUserId),
                    "Select a member of your household.");

                await LoadMembersAsync(model, user.HouseholdId.Value);
                return View(model);
            }

            var chore = new Chore
            {
                HouseholdId = user.HouseholdId.Value,
                ChoreName = model.ChoreName.Trim(),
                Description = model.Description?.Trim(),
                DueDate = model.DueDate,
                TaskStatus = "Pending",
                CreatedAt = DateTime.UtcNow
            };

            _context.Chores.Add(chore);
            await _context.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(model.AssignedUserId))
            {
                var assignment = new ChoreAssignment
                {
                    ChoreId = chore.Id,
                    UserId = model.AssignedUserId,
                    AssignedDate = DateTime.UtcNow,
                    IsCompleted = false
                };

                _context.ChoreAssignments.Add(assignment);
                await _context.SaveChangesAsync();
            }

            TempData["SuccessMessage"] = "Chore created successfully!";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var user = await GetCurrentUserAsync();

            if (user?.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            var chore = await _context.Chores
                .Include(c => c.Assignments)
                .FirstOrDefaultAsync(c =>
                    c.Id == id &&
                    c.HouseholdId == user.HouseholdId.Value);

            if (chore == null)
                return NotFound();

            var model = new ChoreViewModel
            {
                Id = chore.Id,
                ChoreName = chore.ChoreName,
                Description = chore.Description,
                DueDate = chore.DueDate,
                AssignedUserId = chore.Assignments
                    .Select(a => a.UserId)
                    .FirstOrDefault()
            };

            await LoadMembersAsync(model, user.HouseholdId.Value);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ChoreViewModel model)
        {
            var user = await GetCurrentUserAsync();

            if (user?.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            var chore = await _context.Chores
                .Include(c => c.Assignments)
                .FirstOrDefaultAsync(c =>
                    c.Id == model.Id &&
                    c.HouseholdId == user.HouseholdId.Value);

            if (chore == null)
                return NotFound();

            if (!ModelState.IsValid)
            {
                await LoadMembersAsync(model, user.HouseholdId.Value);
                return View(model);
            }

            if (!await IsHouseholdMemberAsync(
                model.AssignedUserId, user.HouseholdId.Value))
            {
                ModelState.AddModelError(
                    nameof(model.AssignedUserId),
                    "Select a member of your household.");

                await LoadMembersAsync(model, user.HouseholdId.Value);
                return View(model);
            }

            chore.ChoreName = model.ChoreName.Trim();
            chore.Description = model.Description?.Trim();
            chore.DueDate = model.DueDate;

            // Replace the current assignment with the selected member.
            _context.ChoreAssignments.RemoveRange(chore.Assignments);

            if (!string.IsNullOrWhiteSpace(model.AssignedUserId))
            {
                _context.ChoreAssignments.Add(new ChoreAssignment
                {
                    ChoreId = chore.Id,
                    UserId = model.AssignedUserId,
                    AssignedDate = DateTime.UtcNow,
                    IsCompleted = false
                });
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Chore updated successfully!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await GetCurrentUserAsync();

            if (user?.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            var chore = await _context.Chores
                .FirstOrDefaultAsync(c =>
                    c.Id == id &&
                    c.HouseholdId == user.HouseholdId.Value);

            if (chore == null)
                return NotFound();

            _context.Chores.Remove(chore);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Chore deleted successfully!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleCompletion(int assignmentId)
        {
            var user = await GetCurrentUserAsync();

            if (user?.HouseholdId == null)
                return RedirectToAction("Create", "Household");

            var assignment = await _context.ChoreAssignments
                .Include(a => a.Chore)
                .FirstOrDefaultAsync(a =>
                    a.Id == assignmentId &&
                    a.UserId == user.Id &&
                    a.Chore != null &&
                    a.Chore.HouseholdId == user.HouseholdId.Value);

            if (assignment == null)
                return NotFound();

            assignment.IsCompleted = !assignment.IsCompleted;
            assignment.CompletedAt = assignment.IsCompleted
                ? DateTime.UtcNow
                : null;

            // Chore is Completed only when all assigned members finish.
            var allAssignments = await _context.ChoreAssignments
                .Where(a => a.ChoreId == assignment.ChoreId)
                .ToListAsync();

            assignment.Chore!.TaskStatus =
                allAssignments.Count > 0 &&
                allAssignments.All(a => a.IsCompleted)
                    ? "Completed"
                    : "Pending";

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = assignment.IsCompleted
                ? "Chore marked as completed!"
                : "Chore marked as pending!";

            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> IsHouseholdMemberAsync(
            string? userId, int householdId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return true; // Unassigned chores are allowed.

            return await _context.Users.AnyAsync(u =>
                u.Id == userId &&
                u.HouseholdId == householdId);
        }
    }
}
