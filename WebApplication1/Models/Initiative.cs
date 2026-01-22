using System;

namespace WebApplication1.Models
{
    public class Initiative
    {
        public int Id { get; set; }
        public string Title { get; set; } = null!;
        public string? Description { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string Status { get; set; } = "Draft"; // Draft, Published, Cancelled
        public int CreatedByUserId { get; set; }

        // Optional navigation properties
        // public User? CreatedBy { get; set; }
    }
}
