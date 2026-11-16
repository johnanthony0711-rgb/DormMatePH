
using System.ComponentModel.DataAnnotations;

namespace DormMatePH.Models
{
    public class ChoreAssignment
    {
        public int Id { get; set; }

        [Required]
        public int ChoreId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public DateTime AssignedDate { get; set; }

        public bool IsCompleted { get; set; } = false;

        public DateTime? CompletedAt { get; set; }

        public Chore? Chore { get; set; }

        public User? User { get; set; }
    }
}

