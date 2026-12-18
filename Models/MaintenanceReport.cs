
using System;
using System.ComponentModel.DataAnnotations;
using DormMatePH.Models;

namespace DormMatePH.Models
{
    public class MaintenanceReport
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Location { get; set; }

        [Required]
        public MaintenancePriority Priority { get; set; }
            = MaintenancePriority.Medium;

        [Required]
        public MaintenanceStatus Status { get; set; }
            = MaintenanceStatus.Open;

        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        public DateTime? CompletedAt { get; set; }

        [Required]
        public string ReportedByUserId { get; set; }
            = string.Empty;

        public User? ReportedByUser { get; set; }

        public int HouseholdId { get; set; }

        public Household? Household { get; set; }
    }

    public enum MaintenancePriority
    {
        Low = 1,
        Medium = 2,
        High = 3,
        Urgent = 4
    }

    public enum MaintenanceStatus
    {
        Open = 1,
        InProgress = 2,
        Completed = 3
    }
}
