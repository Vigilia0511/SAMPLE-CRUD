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

            // Non-admin users may only view their own Person record.
            var isAdmin = User.IsInRole("Admin");

            if (id == null)
            {
                if (isAdmin)
                {
                    // List view for admins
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

                // Non-admin: show their own person or redirect to profile creation
                if (!User.Identity?.IsAuthenticated ?? true)
                {
                    return Challenge();
                }

                // find linked person id from claim or Users table
                int? personId = null;
                var personIdClaim = User.Claims.FirstOrDefault(c => c.Type == "PersonId")?.Value;
                if (!string.IsNullOrWhiteSpace(personIdClaim) && int.TryParse(personIdClaim, out var pid))
                {
                    personId = pid;
                }
                else
                {
                    var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "UserId")?.Value;
                    if (!string.IsNullOrWhiteSpace(userIdClaim) && int.TryParse(userIdClaim, out var uid))
                    {
                        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == uid);
                        if (user?.PersonId != null) personId = user.PersonId;
                    }
                }

                if (personId == null)
                {
                    // Send user to profile page to create/associate their Person
                    return RedirectToPage("/Account/Profile");
                }

                // Show detail view for the linked person
                IsListView = false;
                Person = await _db.People.AsNoTracking().FirstOrDefaultAsync(p => p.Id == personId.Value);
                if (Person == null) return NotFound();

                if (SupportsCreatedAt)
                {
                    var today = DateTime.UtcNow.Date;
                    AddedToday = await _db.People.CountAsync(p => EF.Property<DateTime>(p, "CreatedAt") >= today);
                }

                return Page();
            }

            // id supplied: admin may view any; non-admin may view only their own
            if (!isAdmin)
            {
                if (!User.Identity?.IsAuthenticated ?? true)
                {
                    return Challenge();
                }

                int? personId = null;
                var personIdClaim = User.Claims.FirstOrDefault(c => c.Type == "PersonId")?.Value;
                if (!string.IsNullOrWhiteSpace(personIdClaim) && int.TryParse(personIdClaim, out var pid))
                {
                    personId = pid;
                }
                else
                {
                    var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "UserId")?.Value;
                    if (!string.IsNullOrWhiteSpace(userIdClaim) && int.TryParse(userIdClaim, out var uid))
                    {
                        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == uid);
                        if (user?.PersonId != null) personId = user.PersonId;
                    }
                }

                if (personId == null) return Forbid();

                if (id.Value != personId.Value) return Forbid();
            }

            // Detail view for a single person (admin or allowed non-admin)
            IsListView = false;
            Person = await _db.People.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id.Value);
            if (Person == null) return NotFound();

            if (SupportsCreatedAt)
            {
                var today = DateTime.UtcNow.Date;
                AddedToday = await _db.People.CountAsync(p => EF.Property<DateTime>(p, "CreatedAt") >= today);
            }

            return Page();
        }
    }
}