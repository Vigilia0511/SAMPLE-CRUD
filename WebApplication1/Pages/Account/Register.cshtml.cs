using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Helpers;
using WebApplication1.Models;

namespace WebApplication1.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        public RegisterModel(ApplicationDbContext db) => _db = db;

        [BindProperty]
        public RegisterInput Input { get; set; } = new();

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            // Use email as username (normalized to lower-case)
            var rawEmail = Input.Email?.Trim();
            if (string.IsNullOrWhiteSpace(rawEmail))
            {
                ModelState.AddModelError(string.Empty, "Email is required.");
                return Page();
            }

            var emailNormalized = rawEmail.ToLowerInvariant();

            // Check for existing user case-insensitively
            var existingUser = await _db.Users.SingleOrDefaultAsync(u => u.Username.ToLower() == emailNormalized);
            if (existingUser != null)
            {
                ModelState.AddModelError(string.Empty, "An account with this email already exists.");
                return Page();
            }

            // Create Person record (store normalized email)
            var person = new Person
            {
                FirstName = Input.FirstName?.Trim() ?? string.Empty,
                LastName = Input.LastName?.Trim() ?? string.Empty,
                Email = emailNormalized,
                CreatedAt = System.DateTime.UtcNow
            };

            _db.People.Add(person);
            await _db.SaveChangesAsync();

            // Create password hash
            PasswordHelper.CreatePasswordHash(Input.Password, out var hash, out var salt);

            var user = new User
            {
                Username = emailNormalized,
                PasswordHash = hash,
                PasswordSalt = salt,
                Role = "User",
                PersonId = person.Id
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            // Redirect to login
            return RedirectToPage("/Index");
        }
    }

    public class RegisterInput
    {
        [Required]
        [Display(Name = "First name")]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Last name")]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MinLength(8)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [Compare(nameof(Password))]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
