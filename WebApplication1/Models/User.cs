using System;

namespace WebApplication1.Models
{
    public class User
    {
        public int Id { get; set; }

        public string Username { get; set; } = null!;

        // PBKDF2 hash and salt stored as base64 strings to match NVARCHAR columns
        public string PasswordHash { get; set; } = null!;

        public string PasswordSalt { get; set; } = null!;

        // Role: "Admin" or "User" (default)
        public string Role { get; set; } = "User";

        // Optional link to People.Person (created when admin creates a Person)
        public int? PersonId { get; set; }
    }
}