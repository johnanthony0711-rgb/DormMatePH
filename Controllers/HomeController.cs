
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

            if (user.HouseholdId.HasValue)
            {
                model.HouseholdName = await _context.Households
                    .Where(h => h.Id == user.HouseholdId.Value)
                    .Select(h => h.HouseholdName)
                    .FirstOrDefaultAsync();

                model.RecentAbsences = await _context.PresenceRecords
                    .Where(p => p.UserId == user.Id)
                    .OrderByDescending(p => p.StartDate)
                    .Take(5)
                    .ToListAsync();

                model.RecentAbsenceCount = model.RecentAbsences.Count;
            }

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



