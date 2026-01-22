using System.ComponentModel.DataAnnotations;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Helpers;
using WebApplication1.Models;

namespace WebApplication1.Pages.People
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _db;

        public IndexModel(ApplicationDbContext db) => _db = db;

        // List of usernames to populate the selector (kept for potential future use)
        public IList<string> Usernames { get; set; } = new List<string>();

        [BindProperty]
        public ChangePasswordInput Input { get; set; } = new ChangePasswordInput();

        // Message shown after a successful password change
        [TempData]
        public string? SuccessMessage { get; set; }

        public async Task OnGetAsync()
        {
            Usernames = await _db.Users
                .AsNoTracking()
                .OrderBy(u => u.Username)
                .Select(u => u.Username)
                .ToListAsync();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            // Repopulate usernames for redisplay (if you still use them)
            Usernames = await _db.Users
                .AsNoTracking()
                .OrderBy(u => u.Username)
                .Select(u => u.Username)
                .ToListAsync();

            // Server-side model validation (DataAnnotations) runs before this.
            if (!ModelState.IsValid)
            {
                return Page();
            }

            // Determine username from the currently authenticated user instead of an input field
            var username = User.Identity?.Name;
            if (string.IsNullOrWhiteSpace(username))
            {
                ModelState.AddModelError(string.Empty, "Unable to determine the current user. Please sign in again.");
                return Page();
            }

            // Compare new/confirm and attach the error to the field-level name that the tag helpers use:
            // the input names are "Input.NewPassword" and "Input.ConfirmPassword"
            if (Input.NewPassword != Input.ConfirmPassword)
            {
                ModelState.AddModelError("Input.ConfirmPassword", "Passwords do not match.");
                return Page();
            }

            var user = await _db.Users.SingleOrDefaultAsync(u => u.Username == username);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "User not found.");
                return Page();
            }

            // Verify current password and attach error to Input.CurrentPassword on failure
            if (!PasswordHelper.VerifyPassword(Input.CurrentPassword ?? string.Empty, user.PasswordHash, user.PasswordSalt))
            {
                ModelState.AddModelError("Input.CurrentPassword", "Current password is incorrect.");
                return Page();
            }

            // Create new hash/salt and save
            PasswordHelper.CreatePasswordHash(Input.NewPassword!, out var newHash, out var newSalt);
            user.PasswordHash = newHash;
            user.PasswordSalt = newSalt;

            await _db.SaveChangesAsync();

            SuccessMessage = "Password updated successfully.";

            // Clear sensitive fields
            Input.CurrentPassword = string.Empty;
            Input.NewPassword = string.Empty;
            Input.ConfirmPassword = string.Empty;

            return Page();
        }
    }

    public class ChangePasswordInput
    {
        [Required]
        [DataType(DataType.Password)]
        public string? CurrentPassword { get; set; }

        [Required]
        [DataType(DataType.Password)]
        [MinLength(8, ErrorMessage = "Password must be at least {1} characters.")]
        public string? NewPassword { get; set; }

        [Required]
        [DataType(DataType.Password)]
        public string? ConfirmPassword { get; set; }
    }
}