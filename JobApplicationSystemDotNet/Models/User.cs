using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobApplicationSystemDotNet.Models
{
    [Table("users")]
    public class User
    {
        [Column("id")]
        public int Id { get; set; }

        [Column("fullname")]
        [Display(Name = "Full Name")]
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100, ErrorMessage = "Full name cannot exceed 100 characters.")]
        public string FullName { get; set; } = string.Empty;

        [Column("email")]
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(100, ErrorMessage = "Email cannot exceed 100 characters.")]
        public string Email { get; set; } = string.Empty;

        [Column("password")]
        [Required(ErrorMessage = "Password is required.")]
        [StringLength(255, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Column("role")]
        [Display(Name = "I am an")]
        [Required(ErrorMessage = "Please choose a role.")]
        [RegularExpression("Employer|Employee", ErrorMessage = "Role must be Employer or Employee.")]
        public string Role { get; set; } = "Employee";

        // Only for employers (checked in AccountController.Register)
        [Column("company")]
        [Display(Name = "Company Name")]
        [StringLength(150, ErrorMessage = "Company cannot exceed 150 characters.")]
        public string? Company { get; set; }

        [Column("created_at")]
        [Display(Name = "Registered On")]
        public DateTime CreatedAt { get; set; }

        // An employee can have many applications
        public ICollection<Application> Applications { get; set; } = new List<Application>();

        // An employer can post many jobs
        public ICollection<Job> Jobs { get; set; } = new List<Job>();
    }
}
