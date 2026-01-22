using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Pages.People
{
    // Require authentication for this page, but allow owner users as well as admins to edit.
    [Authorize]
    public class EditModel : PageModel
    {
        private readonly ApplicationDbContext _db;

        public EditModel(ApplicationDbContext db) => _db = db;

        [BindProperty]
        public Person Person { get; set; } = new Person();

        // capture return URL so we can navigate back after save/cancel
        [BindProperty]
        public string? ReturnUrl { get; set; }

        // list view
        public IList<Person> People { get; set; } = new List<Person>();

        // true when requested id not found (or DB empty)
        public bool NotFoundOrEmpty { get; set; }

        // true when no id was supplied (show list view)
        public bool IsListView { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            var isAdmin = User.IsInRole("Admin");

            // set ReturnUrl from Referer header but only keep a local path (so Url.IsLocalUrl will accept it on POST)
            var referer = Request.Headers["Referer"].ToString();
            if (!string.IsNullOrWhiteSpace(referer))
            {
                try
                {
                    var uri = new Uri(referer);
                    var currentAuthority = $"{Request.Scheme}://{Request.Host.Value}";
                    if (uri.IsAbsoluteUri && string.Equals(uri.GetLeftPart(UriPartial.Authority), currentAuthority, StringComparison.OrdinalIgnoreCase))
                    {
                        // use PathAndQuery so it's treated as a local URL
                        ReturnUrl = uri.PathAndQuery + uri.Fragment;
                    }
                }
                catch
                {
                    // ignore malformed Referer
                }
            }

            if (id == null)
            {
                // If admin show list view
                if (isAdmin)
                {
                    IsListView = true;
                    People = await _db.People.AsNoTracking().ToListAsync();
                    return Page();
                }

                // Non-admin: redirect to their own edit page or profile creation if missing
                if (!User.Identity?.IsAuthenticated ?? true)
                {
                    return Challenge();
                }

                var personIdClaim = User.Claims.FirstOrDefault(c => c.Type == "PersonId")?.Value;
                int? personId = null;
                if (!string.IsNullOrWhiteSpace(personIdClaim) && int.TryParse(personIdClaim, out var pid)) personId = pid;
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
                    return RedirectToPage("/Account/Profile");
                }

                return RedirectToPage("./Edit", new { id = personId.Value });
            }

            // id supplied: admin may view any; non-admin may view only their own
            if (!isAdmin)
            {
                if (!User.Identity?.IsAuthenticated ?? true) return Challenge();

                var personIdClaim = User.Claims.FirstOrDefault(c => c.Type == "PersonId")?.Value;
                int? personId = null;
                if (!string.IsNullOrWhiteSpace(personIdClaim) && int.TryParse(personIdClaim, out var pid)) personId = pid;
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

            // Ensure the person exists
            var exists = await _db.People.AnyAsync(p => p.Id == Person.Id);
            if (!exists)
            {
                ModelState.AddModelError(string.Empty, "The person no longer exists.");
                NotFoundOrEmpty = true;
                return Page();
            }

            // Authorization: non-admins may only update their own person
            var isAdmin = User.IsInRole("Admin");
            if (!isAdmin)
            {
                var personIdClaim = User.Claims.FirstOrDefault(c => c.Type == "PersonId")?.Value;
                int? personId = null;
                if (!string.IsNullOrWhiteSpace(personIdClaim) && int.TryParse(personIdClaim, out var pid)) personId = pid;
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
                if (Person.Id != personId.Value) return Forbid();
            }

            // Perform update - attach and save
            _db.Attach(Person).State = EntityState.Modified;
            await _db.SaveChangesAsync();

            // If ReturnUrl is provided and is a local URL, redirect back there
            if (!string.IsNullOrWhiteSpace(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
            {
                return LocalRedirect(ReturnUrl);
            }

            // If no safe ReturnUrl, emit a minimal HTML response that calls history.back()
            // so the browser navigates back like the Back button. This handles cases where
            // the user arrived from another page and no ReturnUrl was captured.
            var script = "<html><head><meta charset=\"utf-8\"></head><body><script>try{ if(history.length>1) history.back(); else window.location.href='/People/Index'; }catch(e){ window.location.href='/People/Index'; }</script></body></html>";
            return new ContentResult { Content = script, ContentType = "text/html" };
        }
    }
}