using System.Security.Claims;
using JobApplicationSystemDotNet.Data;
using JobApplicationSystemDotNet.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationSystemDotNet.Controllers
{
    [Authorize(Roles = "Employer")] // every action here is for employers, unless marked [AllowAnonymous]
    public class JobsController : Controller
    {
        private readonly AppDbContext _context;

        public JobsController(AppDbContext context)
        {
            _context = context;
        }

        // Id of the logged-in user, read from the login cookie
        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // READ: everyone sees all jobs, an employer sees only the jobs they posted
        [AllowAnonymous]
        public async Task<IActionResult> Index(string? search)
        {
            var query = _context.Jobs.Include(j => j.Applications).AsQueryable();

            if (User.IsInRole("Employer"))
            {
                query = query.Where(j => j.EmployerId == CurrentUserId);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(j => j.Title.Contains(search) ||
                                         j.Company.Contains(search) ||
                                         j.Location.Contains(search));
            }

            ViewData["Search"] = search;
            var jobs = await query.OrderByDescending(j => j.CreatedAt).ToListAsync();
            return View(jobs);
        }

        // READ: one job's full details
        [AllowAnonymous]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var job = await _context.Jobs
                .Include(j => j.Employer)
                .FirstOrDefaultAsync(j => j.Id == id);
            if (job == null) return NotFound();

            // If this employee already applied, send the application to the view (null = not applied)
            if (User.IsInRole("Employee"))
            {
                ViewData["MyApplication"] = await _context.Applications
                    .FirstOrDefaultAsync(a => a.JobId == id && a.UserId == CurrentUserId);
            }

            return View(job);
        }

        // CREATE: show empty form, company filled in from the employer's account
        public async Task<IActionResult> Create()
        {
            return View(new Job { Company = await CurrentCompanyAsync() });
        }

        // CREATE: save the form
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Title,Description,Company,Location,Salary,Deadline")] Job job)
        {
            job.EmployerId = CurrentUserId;            // the job belongs to whoever is logged in
            job.Company = await CurrentCompanyAsync(); // always the employer's own company
            CheckDeadline(job);
            await CheckDuplicateAsync(job);

            if (!ModelState.IsValid)
            {
                return View(job);
            }

            job.CreatedAt = DateTime.Now;

            try
            {
                _context.Add(job);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError("", "Could not save the job. Please try again.");
                return View(job);
            }

            TempData["Success"] = "Job created successfully.";
            return RedirectToAction(nameof(Index));
        }

        // UPDATE: load the existing job into the form
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var job = await _context.Jobs.FindAsync(id);
            if (job == null) return NotFound();
            if (job.EmployerId != CurrentUserId) return Forbid(); // not your job

            return View(job);
        }

        // UPDATE: save the changes
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id,
            [Bind("Id,Title,Description,Company,Location,Salary,Deadline")] Job job)
        {
            if (id != job.Id) return NotFound();

            var existing = await _context.Jobs.FindAsync(id);
            if (existing == null) return NotFound();
            if (existing.EmployerId != CurrentUserId) return Forbid();

            job.Company = existing.Company; // company cannot be changed here
            CheckDeadline(job);
            await CheckDuplicateAsync(job);

            if (!ModelState.IsValid)
            {
                return View(job);
            }

            existing.Title = job.Title;
            existing.Description = job.Description;
            existing.Location = job.Location;
            existing.Salary = job.Salary;
            existing.Deadline = job.Deadline;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError("", "Could not save the changes. Please try again.");
                return View(job);
            }

            TempData["Success"] = "Job updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // DELETE: confirmation page
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var job = await _context.Jobs.FirstOrDefaultAsync(j => j.Id == id);
            if (job == null) return NotFound();
            if (job.EmployerId != CurrentUserId) return Forbid();

            return View(job);
        }

        // DELETE: perform the delete after confirmation
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var job = await _context.Jobs.FindAsync(id);
            if (job == null) return RedirectToAction(nameof(Index));
            if (job.EmployerId != CurrentUserId) return Forbid();

            // The database will not allow deleting a job that has applications (foreign key)
            if (await _context.Applications.AnyAsync(a => a.JobId == id))
            {
                TempData["Error"] = "This job has applications, so it cannot be deleted.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.Jobs.Remove(job);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Job deleted successfully.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "Could not delete the job. Please try again.";
            }
            return RedirectToAction(nameof(Index));
        }

        // The company name saved on the logged-in employer's account
        private async Task<string> CurrentCompanyAsync()
        {
            var employer = await _context.Users.FindAsync(CurrentUserId);
            return employer?.Company ?? string.Empty;
        }

        // Deadline check: cannot be in the past
        private void CheckDeadline(Job job)
        {
            if (job.Deadline.HasValue && job.Deadline.Value.Date < DateTime.Today)
            {
                ModelState.AddModelError("Deadline", "Deadline cannot be in the past.");
            }
        }

        // Duplicate check: same title at the same company
        private async Task CheckDuplicateAsync(Job job)
        {
            bool exists = await _context.Jobs.AnyAsync(j =>
                j.Title == job.Title &&
                j.Company == job.Company &&
                j.Id != job.Id);

            if (exists)
            {
                ModelState.AddModelError("Title",
                    "This job has already been posted by this company.");
            }
        }
    }
}
