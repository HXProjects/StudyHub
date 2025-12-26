using System.ComponentModel.DataAnnotations;

namespace StudyHub.Domain.Repetition
{
    public class StudyEntry
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Category is required")]
        [StringLength(100, ErrorMessage = "Category cannot exceed 100 characters")]
        public string Category { get; set; } = string.Empty;

        [Required(ErrorMessage = "Topic is required")]
        [StringLength(200, ErrorMessage = "Topic cannot exceed 200 characters")]
        public string Topic { get; set; } = string.Empty;

        [Required(ErrorMessage = "Unit is required")]
        [StringLength(100, ErrorMessage = "Unit cannot exceed 100 characters")]
        public string Unit { get; set; } = string.Empty;

        [Required(ErrorMessage = "Start Date is required")]
        public DateTime StartDate { get; set; }

        public TimeSpan Estimated { get; set; }
        public TimeSpan Actual { get; set; }

        [Required(ErrorMessage = "Content is required")]
        [StringLength(5000, ErrorMessage = "Content cannot exceed 5000 characters")]
        public string Content { get; set; } = string.Empty;
    }
}
