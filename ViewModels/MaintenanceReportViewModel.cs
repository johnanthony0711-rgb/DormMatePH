
using System;
using System.ComponentModel.DataAnnotations;
using DormMatePH.Models;

namespace DormMatePH.ViewModels
{
    public class MaintenanceReportViewModel
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Issue Title")]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(1000)]
        [Display(Name = "Description")]
        public string Description { get; set; } = string.Empty;

        [StringLength(100)]
        [Display(Name = "Location")]
        public string? Location { get; set; }

        [Required]
        [Display(Name = "Priority")]
        public MaintenancePriority Priority { get; set; }
            = MaintenancePriority.Medium;

        public MaintenanceStatus Status { get; set; }
            = MaintenanceStatus.Open;

        public DateTime CreatedAt { get; set; }

        public DateTime? CompletedAt { get; set; }

        public string ReportedByUserId { get; set; }
            = string.Empty;

        public string ReportedByName { get; set; }
            = string.Empty;
    }
}
