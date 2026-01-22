using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebApplication1.Data;
using WebApplication1.Models;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Pages.Account
{
    [Authorize]
    public class ProfileModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        public ProfileModel(ApplicationDbContext db) => _db = db;

        [BindProperty]
        public Person Person { get; set; } = new Person();

        public async Task<IActionResult> OnGetAsync()
        {
            // Prefer PersonId claim (set at sign-in). Fall back to mapping via UserId -> Users.PersonId if needed.
            var personIdClaim = User.Claims.FirstOrDefault(c => c.Type == "PersonId")?.Value;
            int? personId = null;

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
                // Try to find an existing Person by the current user's username (commonly an email)
                var username = User.Identity?.Name;
                if (!string.IsNullOrWhiteSpace(username))
                {
                    var normalized = username.Trim();

                    // Try to find a People row with matching email (case-insensitive)
                    var personByEmail = await _db.People.AsNoTracking()
                        .FirstOrDefaultAsync(p => p.Email != null && p.Email.Trim().ToLower() == normalized.ToLower());

                    if (personByEmail != null)
                    {
                        // Show the database-backed person record
                        Person = personByEmail;

                        // Also, if the Users row exists and doesn't have PersonId set, set it for future requests
                        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "UserId")?.Value;
                        if (!string.IsNullOrWhiteSpace(userIdClaim) && int.TryParse(userIdClaim, out var uid))
                        {
                            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == uid);
                            if (user != null && user.PersonId == null)
                            {
                                user.PersonId = Person.Id;
                                _db.Users.Update(user);
                                await _db.SaveChangesAsync();
                            }
                        }

                        return Page();
                    }

                    // Fallback: prefill Email and infer names from username local-part for UX
                    Person.Email = username;
                    var local = username.Split('@')[0];
                    var parts = local.Split(new[] { '.', '_', '-', ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length == 1)
                    {
                        Person.FirstName = Capitalize(parts[0]);
                    }
                    else if (parts.Length >= 2)
                    {
                        Person.FirstName = Capitalize(parts[0]);
                        Person.LastName = Capitalize(parts[parts.Length - 1]);
                    }
                }

                return Page();
            }

            var person = await _db.People.FirstOrDefaultAsync(p => p.Id == personId.Value);
            if (person == null)
            {
                // Prefill from username if person missing
                var username = User.Identity?.Name;
                if (!string.IsNullOrWhiteSpace(username))
                {
                    Person.Email = username;
                    var local = username.Split('@')[0];
                    var parts = local.Split(new[] { '.', '_', '-', ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length == 1)
                    {
                        Person.FirstName = Capitalize(parts[0]);
                    }
                    else if (parts.Length >= 2)
                    {
                        Person.FirstName = Capitalize(parts[0]);
                        Person.LastName = Capitalize(parts[parts.Length - 1]);
                    }
                }

                return Page();
            }

            Person = person;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            // Determine current user's linked person id (if any)
            var personIdClaim = User.Claims.FirstOrDefault(c => c.Type == "PersonId")?.Value;
            int? linkedPersonId = null;
            var userIdClaimRoot = User.Claims.FirstOrDefault(c => c.Type == "UserId")?.Value;
            int? currentUserId = null;
            if (!string.IsNullOrWhiteSpace(userIdClaimRoot) && int.TryParse(userIdClaimRoot, out var tmpUid)) currentUserId = tmpUid;

            if (!string.IsNullOrWhiteSpace(personIdClaim) && int.TryParse(personIdClaim, out var pid))
            {
                linkedPersonId = pid;
            }
            else if (currentUserId != null)
            {
                var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == currentUserId.Value);
                if (user?.PersonId != null) linkedPersonId = user.PersonId;
            }

            // If form included a Person.Id prefer updating that person record (user may be linking existing person)
            if (Person.Id > 0)
            {
                // Authorization: non-admins may only update their own linked person
                if (linkedPersonId != null && Person.Id != linkedPersonId.Value && !User.IsInRole("Admin"))
                {
                    return Forbid();
                }

                var existing = await _db.People.FirstOrDefaultAsync(p => p.Id == Person.Id);
                if (existing == null) return NotFound();

                existing.FirstName = Person.FirstName;
                existing.LastName = Person.LastName;
                existing.Email = Person.Email;

                _db.People.Update(existing);
                await _db.SaveChangesAsync();

                // Ensure Users.PersonId is set for current user if missing
                if (currentUserId != null)
                {
                    var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == currentUserId.Value);
                    if (user != null && user.PersonId == null)
                    {
                        user.PersonId = existing.Id;
                        _db.Users.Update(user);
                        await _db.SaveChangesAsync();
                    }
                }

                return RedirectToPage();
            }

            // No Person.Id provided: either create new person or update linked person
            if (linkedPersonId != null)
            {
                // Update linked person
                var existing = await _db.People.FirstOrDefaultAsync(p => p.Id == linkedPersonId.Value);
                if (existing == null) return NotFound();

                existing.FirstName = Person.FirstName;
                existing.LastName = Person.LastName;
                existing.Email = Person.Email;

                _db.People.Update(existing);
                await _db.SaveChangesAsync();
                return RedirectToPage();
            }

            // Create new Person and link it to the current user
            Person.CreatedAt = DateTime.UtcNow;
            _db.People.Add(Person);
            await _db.SaveChangesAsync();

            if (currentUserId != null)
            {
                var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == currentUserId.Value);
                if (user != null)
                {
                    user.PersonId = Person.Id;
                    _db.Users.Update(user);
                    await _db.SaveChangesAsync();
                }
            }

            return RedirectToPage();
        }

        private static string Capitalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            s = s.Replace("-", " ");
            return char.ToUpperInvariant(s[0]) + s.Substring(1).ToLowerInvariant();
        }
    }
}
