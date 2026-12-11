using System.Security.Claims;
using JobApplicationSystemDotNet.Data;
using JobApplicationSystemDotNet.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationSystemDotNet.Controllers
{
    [Authorize] // must be logged in for every action here
    public class ApplicationsController : Controller
    {
        private readonly AppDbContext _context;

        public ApplicationsController(AppDbContext context)
        {
            _context = context;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // READ: employee sees their own applications, employer sees applications to their jobs
        public async Task<IActionResult> Index()
        {
            var query = _context.Applications
                .Include(a => a.Job)   // JOIN jobs
                .Include(a => a.User)  // JOIN users
                .AsQueryable();

            if (User.IsInRole("Employer"))
                query = query.Where(a => a.Job!.EmployerId == CurrentUserId);
            else
                query = query.Where(a => a.UserId == CurrentUserId);

            var applications = await query.OrderByDescending(a => a.AppliedAt).ToListAsync();
            return View(applications);
        }

        // CREATE (employee): show the apply form for one job
        [Authorize(Roles = "Employee")]
        public async Task<IActionResult> Create(int? jobId)
        {
            if (jobId == null) return NotFound();

            var job = await _context.Jobs.FindAsync(jobId);
            if (job == null) return NotFound();

            ViewData["Job"] = job;
            return View(new Application { JobId = job.Id });
        }

        // CREATE (employee): save the application
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Employee")]
        public async Task<IActionResult> Create([Bind("JobId,Cv")] Application application)
        {
            var job = await _context.Jobs.FindAsync(application.JobId);
            if (job == null) return NotFound();

            if (job.Deadline.HasValue && job.Deadline.Value.Date < DateTime.Today)
            {
                ModelState.AddModelError("", "The deadline for this job has passed.");
            }

            // Duplicate check: the database also has UNIQUE(user_id, job_id)
            if (await _context.Applications.AnyAsync(a => a.JobId == job.Id && a.UserId == CurrentUserId))
            {
                ModelState.AddModelError("", "You have already applied for this job.");
            }

            if (!ModelState.IsValid)
            {
                ViewData["Job"] = job;
                return View(application);
            }

            // These are set by the server, never taken from the form
            application.UserId = CurrentUserId;
            application.Status = "Pending";
            application.AppliedAt = DateTime.Now;

            try
            {
                _context.Applications.Add(application);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError("", "Could not submit your application. Please try again.");
                ViewData["Job"] = job;
                return View(application);
            }

            TempData["Success"] = $"You applied for \"{job.Title}\".";
            return RedirectToAction(nameof(Index));
        }

        // UPDATE: employee edits their CV (while Pending), employer changes the status
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var application = await LoadAsync(id.Value);
            if (application == null) return NotFound();
            if (!CanEdit(application)) return Forbid();

            return View(application);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Cv,Status")] Application input)
        {
            if (id != input.Id) return NotFound();

            var application = await LoadAsync(id);
            if (application == null) return NotFound();
            if (!CanEdit(application)) return Forbid();

            if (User.IsInRole("Employer"))
            {
                if (!Application.Statuses.Contains(input.Status))
                    ModelState.AddModelError("Status", "Please choose a valid status.");
                else
                    application.Status = input.Status;
            }
            else
            {
                application.Cv = input.Cv;
            }

            if (!ModelState.IsValid) return View(application);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError("", "Could not save the changes. Please try again.");
                return View(application);
            }

            TempData["Success"] = "Application updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // DELETE (employee): confirmation page to withdraw an application
        [Authorize(Roles = "Employee")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var application = await LoadAsync(id.Value);
            if (application == null) return NotFound();
            if (application.UserId != CurrentUserId) return Forbid();

            return View(application);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Employee")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var application = await _context.Applications.FindAsync(id);
            if (application == null) return RedirectToAction(nameof(Index));
            if (application.UserId != CurrentUserId) return Forbid();

            try
            {
                _context.Applications.Remove(application);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Application withdrawn.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "Could not withdraw the application. Please try again.";
            }
            return RedirectToAction(nameof(Index));
        }

        // Loads one application with its job and applicant
        private Task<Application?> LoadAsync(int id)
        {
            return _context.Applications
                .Include(a => a.Job)
                .Include(a => a.User)
                .FirstOrDefaultAsync(a => a.Id == id);
        }

        // Employer: only for their own jobs. Employee: only their own, and only while Pending.
        private bool CanEdit(Application application)
        {
            if (User.IsInRole("Employer"))
                return application.Job!.EmployerId == CurrentUserId;

            return application.UserId == CurrentUserId && application.Status == "Pending";
        }
    }
}
