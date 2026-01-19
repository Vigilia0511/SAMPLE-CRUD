using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Pages.People
{
    public class DetailsModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        public DetailsModel(ApplicationDbContext db) => _db = db;

        public bool IsListView { get; private set; }
        public List<Person>? People { get; private set; }
        public Person Person { get; private set; } = null!;
        public int TotalPeople { get; private set; }
        public int WithEmailCount { get; private set; }
        public bool SupportsCreatedAt { get; private set; }
        public int AddedToday { get; private set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            SupportsCreatedAt = typeof(Person).GetProperty("CreatedAt") is not null;

            TotalPeople = await _db.People.CountAsync();
            WithEmailCount = await _db.People.CountAsync(p => p.Email != null && p.Email != "");

            if (id == null)
            {
                // List view: show all people
                IsListView = true;
                People = await _db.People
                    .AsNoTracking()
                    .OrderBy(p => p.LastName).ThenBy(p => p.FirstName)
                    .ToListAsync();

                if (SupportsCreatedAt)
                {
                    var today = DateTime.UtcNow.Date;
                    AddedToday = await _db.People.CountAsync(p => EF.Property<DateTime>(p, "CreatedAt") >= today);
                }

                return Page();
            }

            // Detail view for a single person
            IsListView = false;
            Person = await _db.People.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id.Value);
            if (Person == null) return NotFound();

            if (SupportsCreatedAt)
            {
                var today = DateTime.UtcNow.Date;
                AddedToday = await _db.People.CountAsync(p => EF.Property<DateTime>(p, "CreatedAt") >= today);
            }

            // Optionally compute recent or other stats here

            return Page();
        }
    }
}