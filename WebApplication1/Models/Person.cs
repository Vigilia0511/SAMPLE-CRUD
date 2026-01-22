using System;
using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models
{
    public class Person
    {
        public int Id { get; set; }

        [Required]
        public string FirstName { get; set; } = null!;

        [Required]
        public string LastName { get; set; } = null!;

        [EmailAddress]
        public string? Email { get; set; }

        // Added timestamp for creation (UTC)
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}