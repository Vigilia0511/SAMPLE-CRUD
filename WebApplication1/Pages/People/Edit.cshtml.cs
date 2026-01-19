using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Pages.People
{
    public class EditModel : PageModel
    {
        private readonly ApplicationDbContext _db;

        public EditModel(ApplicationDbContext db) => _db = db;

        [BindProperty]
        public Person Person { get; set; } = new Person();

        // list view
        public IList<Person> People { get; set; } = new List<Person>();

        // true when requested id not found (or DB empty)
        public bool NotFoundOrEmpty { get; set; }

        // true when no id was supplied (show list view)
        public bool IsListView { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                IsListView = true;
                People = await _db.People.AsNoTracking().ToListAsync();
                return Page();
            }

            var person = await _db.People.FindAsync(id.Value);
            if (person == null)
            {
                NotFoundOrEmpty = true;
                return Page();
            }

            Person = person;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            var exists = await _db.People.AnyAsync(p => p.Id == Person.Id);
            if (!exists)
            {
                ModelState.AddModelError(string.Empty, "The person no longer exists.");
                NotFoundOrEmpty = true;
                return Page();
            }

            _db.Attach(Person).State = EntityState.Modified;
            await _db.SaveChangesAsync();
            return RedirectToPage("Index");
        }
    }
}