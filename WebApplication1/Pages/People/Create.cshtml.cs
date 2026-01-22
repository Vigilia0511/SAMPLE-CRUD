using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.Helpers;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Pages.People
{
    [Authorize(Roles = "Admin")]
    public class CreateModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        public CreateModel(ApplicationDbContext db) => _db = db;

        [BindProperty]
        public Person Person { get; set; } = new();

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            Person.CreatedAt = DateTime.UtcNow;
            _db.People.Add(Person);
            await _db.SaveChangesAsync();

            // Create associated user account using email as username with default password '123'
            if (!string.IsNullOrWhiteSpace(Person.Email))
            {
                var username = Person.Email.Trim();
                var existingUser = await _db.Users.SingleOrDefaultAsync(u => u.Username == username);
                if (existingUser == null)
                {
                    PasswordHelper.CreatePasswordHash("123", out var hash, out var salt);
                    var user = new User
                    {
                        Username = username,
                        PasswordHash = hash,
                        PasswordSalt = salt,
                        Role = "User"
                    };

                    _db.Users.Add(user);
                    await _db.SaveChangesAsync();
                }
            }

            // After SaveChanges the Person.Id is populated — redirect to the Details page for the newly created person.
            return RedirectToPage("./Details", new { id = Person.Id });
        }
    }
}