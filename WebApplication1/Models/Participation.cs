using System;

namespace WebApplication1.Models
{
    public class Participation
    {
        public int Id { get; set; }
        public int InitiativeId { get; set; }
        public int UserId { get; set; }
        public DateTime JoinedAt { get; set; }
        public string Status { get; set; } = "Joined"; // Joined, Completed

        // Latest update text from the participant (optional)
        public string? LatestUpdate { get; set; }

        // When LatestUpdate was set
        public DateTime? UpdatedAt { get; set; }

        // Optional navigation properties
        // public Initiative? Initiative { get; set; }
        // public User? User { get; set; }
    }
}
