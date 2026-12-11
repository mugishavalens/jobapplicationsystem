using System.Security.Claims;
using JobApplicationSystemDotNet.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationSystemDotNet.Controllers
{
    // Employer's home: company info and figures for the jobs they posted
    [Authorize(Roles = "Employer")]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _context;

        public DashboardController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            int employerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var employer = await _context.Users.FindAsync(employerId);
            if (employer == null) return NotFound();

            // Only this employer's jobs and the applications to them
            var myJobs = _context.Jobs.Where(j => j.EmployerId == employerId);
            var myApplications = _context.Applications.Where(a => a.Job!.EmployerId == employerId);

            ViewData["TotalJobs"] = await myJobs.CountAsync();
            ViewData["OpenJobs"] = await myJobs.CountAsync(j => j.Deadline == null || j.Deadline >= DateTime.Today);
            ViewData["TotalApplications"] = await myApplications.CountAsync();
            ViewData["PendingApplications"] = await myApplications.CountAsync(a => a.Status == "Pending");

            // How many applications have each status, e.g. { "Pending": 3, "Accepted": 1 }
            ViewData["ByStatus"] = await myApplications
                .GroupBy(a => a.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Status, x => x.Count);

            // The 5 most recent applications
            ViewData["Recent"] = await myApplications
                .Include(a => a.Job)
                .Include(a => a.User)
                .OrderByDescending(a => a.AppliedAt)
                .Take(5)
                .ToListAsync();

            return View(employer);
        }
    }
}
