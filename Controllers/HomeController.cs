
using DormMatePH.Data;
using DormMatePH.Models;
using DormMatePH.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace DormMatePH.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public HomeController(
            ApplicationDbContext context,
            UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }


        public async Task<IActionResult> Index()
        {
            var model = new DashboardViewModel
            {
                IsAuthenticated = User.Identity?.IsAuthenticated == true
            };

            if (!model.IsAuthenticated)
                return View(model);

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return View(model);

            model.FullName = user.FullName;
            model.HasHousehold = user.HouseholdId.HasValue;

            if (!user.HouseholdId.HasValue)
                return View(model);

            int householdId = user.HouseholdId.Value;

            model.HouseholdName = await _context.Households
                .Where(h => h.Id == householdId)
                .Select(h => h.HouseholdName)
                .FirstOrDefaultAsync();

            model.HouseholdMemberCount = await _context.Users
                .CountAsync(u => u.HouseholdId == householdId);

            // Presence Tracker records for current user
           model.RecentAbsences = await _context.PresenceRecords
                .Where(p => p.User != null &&
                p.User.HouseholdId == householdId)
               .OrderByDescending(p => p.StartDate)
               .Take(5)
               .ToListAsync();

            model.RecentAbsenceCount = model.RecentAbsences.Count;

            // Utility Bills for current household
            model.UtilityBills = await _context.UtilityBills
                .Where(b => b.HouseholdId == householdId)
                .Include(b => b.UtilitySplits)
                .OrderByDescending(b => b.BillingEndDate)
                .Take(5)
                .ToListAsync();

            model.TotalUtilityBillAmount = model.UtilityBills
                .Sum(b => b.TotalAmount);

            model.TotalUtilityCollected = model.UtilityBills
                .SelectMany(b => b.UtilitySplits)
                .Where(s => s.IsPaid)
                .Sum(s => s.ComputedShare);

            model.TotalUtilityOutstanding = model.UtilityBills
                .SelectMany(b => b.UtilitySplits)
                .Where(s => !s.IsPaid)
                .Sum(s => s.ComputedShare);

            // Chore assignments for current household
            model.MyChoreAssignments = await _context.ChoreAssignments
                .Where(a => a.UserId == user.Id &&
                            a.Chore != null &&
                            a.Chore.HouseholdId == householdId)
                .Include(a => a.Chore)
                .OrderBy(a => a.Chore!.DueDate)
                .Take(5)
                .ToListAsync();

            model.PendingChoreCount = await _context.Chores
                .Where(c => c.HouseholdId == householdId &&
                            c.TaskStatus == "Pending")
                .CountAsync();

            model.CompletedChoreCount = await _context.Chores
                .Where(c => c.HouseholdId == householdId &&
                            c.TaskStatus == "Completed")
                .CountAsync();

            // IOU shares owed by current user
            var myUnsettledSplits = await _context.IOUSplits
                .Where(s => s.UserId == user.Id &&
                            s.SettlementStatus != "Settled" &&
                            s.IOUEntry != null &&
                            s.IOUEntry.HouseholdId == householdId)
                .ToListAsync();

            model.MyUnsettledIOUAmount = myUnsettledSplits
                .Sum(s => s.SplitAmount);

            model.UnsettledIOUCount = myUnsettledSplits.Count;

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id
                    ?? HttpContext.TraceIdentifier
            });
        }
    }
}



