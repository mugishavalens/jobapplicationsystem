using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobApplicationSystemDotNet.Models
{
    [Table("jobs")]
    public class Job
    {
        [Column("id")]
        public int Id { get; set; }

        // The employer (user) who posted this job
        [Column("employer_id")]
        public int? EmployerId { get; set; }
        public User? Employer { get; set; }

        [Column("title")]
        [Required(ErrorMessage = "Job title is required.")]
        [StringLength(150, ErrorMessage = "Title cannot exceed 150 characters.")]
        public string Title { get; set; } = string.Empty;

        [Column("description")]
        [Required(ErrorMessage = "Description is required.")]
        public string Description { get; set; } = string.Empty;

        [Column("company")]
        [Required(ErrorMessage = "Company name is required.")]
        [StringLength(150, ErrorMessage = "Company cannot exceed 150 characters.")]
        public string Company { get; set; } = string.Empty;

        [Column("location")]
        [Required(ErrorMessage = "Location is required.")]
        [StringLength(100, ErrorMessage = "Location cannot exceed 100 characters.")]
        public string Location { get; set; } = string.Empty;

        [Column("salary")]
        [Range(1, 100000000, ErrorMessage = "Salary must be greater than 0.")]
        [DataType(DataType.Currency)]
        public decimal? Salary { get; set; }

        [Column("deadline")]
        [DataType(DataType.Date)]
        public DateTime? Deadline { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; }

        // One job can have many applications
        public ICollection<Application> Applications { get; set; } = new List<Application>();
    }
}