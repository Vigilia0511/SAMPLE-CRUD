using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Pages.People
{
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

            // After SaveChanges the Person.Id is populated — redirect to the Details page for the newly created person.
            return RedirectToPage("./Details", new { id = Person.Id });
        }
    }
}