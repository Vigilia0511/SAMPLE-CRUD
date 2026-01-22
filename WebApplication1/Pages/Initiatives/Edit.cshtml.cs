using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Pages.Initiatives
{
    [Authorize(Roles = "Admin")]
    public class EditModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        public EditModel(ApplicationDbContext db) => _db = db;

        [BindProperty]
        public Initiative Initiative { get; set; } = new Initiative();

        public bool NotFound { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null) return RedirectToPage("Index");

            var initiative = await _db.Initiatives.FindAsync(id.Value);
            if (initiative == null)
            {
                NotFound = true;
                return Page();
            }

            Initiative = initiative;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            var exists = await _db.Initiatives.AnyAsync(i => i.Id == Initiative.Id);
            if (!exists)
            {
                ModelState.AddModelError(string.Empty, "The initiative no longer exists.");
                NotFound = true;
                return Page();
            }

            _db.Attach(Initiative).State = EntityState.Modified;
            await _db.SaveChangesAsync();

            return RedirectToPage("Index");
        }
    }
}
