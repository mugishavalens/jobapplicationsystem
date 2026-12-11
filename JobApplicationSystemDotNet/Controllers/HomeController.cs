using JobApplicationSystemDotNet.Data;
using JobApplicationSystemDotNet.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Security.Claims;

namespace JobApplicationSystemDotNet.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        // Home page = job board: every open job, with an optional search
        public async Task<IActionResult> Index(string? search)
        {
            var query = _context.Jobs
                .Where(j => j.Deadline == null || j.Deadline >= DateTime.Today);

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(j => j.Title.Contains(search) ||
                                         j.Company.Contains(search) ||
                                         j.Location.Contains(search));
            }

            ViewData["Search"] = search;
            var jobs = await query.OrderBy(j => j.Deadline).ToListAsync();

            // For a logged-in employee: which jobs they applied to, and the status
            // e.g. { 1: "Pending", 3: "Accepted" }  (key = job id)
            var myApplications = new Dictionary<int, string>();
            if (User.IsInRole("Employee"))
            {
                int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                myApplications = await _context.Applications
                    .Where(a => a.UserId == userId)
                    .ToDictionaryAsync(a => a.JobId, a => a.Status);
            }
            ViewData["MyApplications"] = myApplications;

            return View(jobs);
        }

        public IActionResult About()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
