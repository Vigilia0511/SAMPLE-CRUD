using System;

namespace WebApplication1.Models
{
    public class Person
    {
        public int Id { get; set; }

        public string FirstName { get; set; } = null!;

        public string LastName { get; set; } = null!;

        public string? Email { get; set; }

        // Added timestamp for creation (UTC)
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}