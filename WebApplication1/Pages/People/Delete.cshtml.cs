using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Pages.People
{
    [Authorize(Roles = "Admin")]
    public class DeleteModel : PageModel
    {
        private readonly ApplicationDbContext _db;

        public DeleteModel(ApplicationDbContext db) => _db = db;

        [BindProperty]
        public Person? Person { get; set; }

        // list view
        public IList<Person> People { get; set; } = new List<Person>();

        // true when no id supplied
        public bool IsListView { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                IsListView = true;
                People = await _db.People.AsNoTracking().ToListAsync();
                return Page();
            }

            Person = await _db.People.FindAsync(id.Value);
            if (Person == null) return NotFound();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int? id)
        {
            // If posted from the list view per-row form, id is supplied.
            // If posted from the confirmation page, route id should be supplied; handle missing id defensively.
            if (id == null && Person == null) return BadRequest();

            var deleteId = id ?? Person!.Id;
            var person = await _db.People.FindAsync(deleteId);
            if (person == null) return NotFound();

            _db.People.Remove(person);
            await _db.SaveChangesAsync();

            // After delete, go back to the list view URL without an id segment (/People/Delete)
            return RedirectToPage("./Delete", new { id = (int?)null });
        }
    }
}