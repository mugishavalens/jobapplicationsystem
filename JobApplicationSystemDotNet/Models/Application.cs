using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobApplicationSystemDotNet.Models
{
    [Table("applications")]
    public class Application
    {
        // Allowed values for Status (used for the dropdown and for checking input)
        public static readonly string[] Statuses = { "Pending", "Reviewed", "Accepted", "Rejected" };

        [Column("id")]
        public int Id { get; set; }

        [Column("user_id")]
        [Display(Name = "Applicant")]
        public int UserId { get; set; }

        [Column("job_id")]
        [Display(Name = "Job")]
        public int JobId { get; set; }

        [Column("cv")]
        [Display(Name = "CV (link or file name)")]
        [StringLength(255, ErrorMessage = "CV cannot exceed 255 characters.")]
        public string? Cv { get; set; }

        [Column("status")]
        [Required(ErrorMessage = "Status is required.")]
        [StringLength(20)]
        public string Status { get; set; } = "Pending";

        [Column("applied_at")]
        [Display(Name = "Applied On")]
        public DateTime AppliedAt { get; set; }

        // Navigation properties: the related user and job (filled with .Include)
        public User? User { get; set; }
        public Job? Job { get; set; }
    }
}
