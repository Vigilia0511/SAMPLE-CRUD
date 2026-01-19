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

        [BindProperty]
        public LoginInput Login { get; set; } = new LoginInput();

        public IList<Person> People { get; set; } = new List<Person>();

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (string.IsNullOrWhiteSpace(Login.Username) || string.IsNullOrWhiteSpace(Login.Password))
            {
                ModelState.AddModelError(string.Empty, "Enter username and password.");
                return Page();
            }

            var user = await _db.Users.SingleOrDefaultAsync(u => u.Username == Login.Username);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid username or password.");
                return Page();
            }

            var valid = PasswordHelper.VerifyPassword(Login.Password, user.PasswordHash, user.PasswordSalt);
            if (!valid)
            {
                ModelState.AddModelError(string.Empty, "Invalid username or password.");
                return Page();
            }

            // Authentication succeeded. For now we simply redirect to the Create page.
            // TODO: replace with real auth (cookie authentication or Identity) for persistent login.
            return RedirectToPage("/People/Create");
        }
    }

    public class LoginInput
    {
        public string Username { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;
    }
}