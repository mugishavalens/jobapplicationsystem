using JobApplicationSystemDotNet.Models;
using Microsoft.AspNetCore.Identity;

namespace JobApplicationSystemDotNet.Data
{
    // Runs once at startup: creates demo accounts if the users table is empty
    public static class DbSeeder
    {
        public static void Seed(AppDbContext db)
        {
            if (db.Users.Any()) return;

            var hasher = new PasswordHasher<User>();

            var employer = new User
            {
                FullName = "Demo Employer",
                Email = "employer@demo.com",
                Role = "Employer",
                Company = "AUCA",
                CreatedAt = DateTime.Now
            };
            employer.Password = hasher.HashPassword(employer, "123456");

            var employee = new User
            {
                FullName = "Demo Employee",
                Email = "employee@demo.com",
                Role = "Employee",
                CreatedAt = DateTime.Now
            };
            employee.Password = hasher.HashPassword(employee, "123456");

            db.Users.AddRange(employer, employee);
            db.SaveChanges();

            // Jobs created before roles existed have no owner: give them to the demo employer
            foreach (var job in db.Jobs.Where(j => j.EmployerId == null))
            {
                job.EmployerId = employer.Id;
            }
            db.SaveChanges();
        }
    }
}
