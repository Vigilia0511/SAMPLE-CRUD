using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Pages.Initiatives
{
    public class DetailsModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        public DetailsModel(ApplicationDbContext db) => _db = db;

        public Initiative Initiative { get; set; } = new Initiative();

        // True if current logged-in user already participates
        public bool IsParticipating { get; set; }

        // Community updates to display
        public List<ParticipationUpdateView> CommunityUpdates { get; set; } = new();

        // Current user's latest update text when participating
        public string? MyLatestUpdate { get; set; }

        public record ParticipationUpdateView(string Username, string? Update, DateTime? UpdatedAt);

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var initiative = await _db.Initiatives.FindAsync(id);
            if (initiative == null) return NotFound();
            Initiative = initiative;

            // load community updates (participant latest updates)
            CommunityUpdates = await (from p in _db.Participations
                                      join u in _db.Users on p.UserId equals u.Id
                                      where p.InitiativeId == id && p.LatestUpdate != null
                                      orderby p.UpdatedAt descending
                                      select new ParticipationUpdateView(u.Username, p.LatestUpdate, p.UpdatedAt))
                                     .ToListAsync();

            // check if current user participates
            if (User.Identity?.IsAuthenticated == true)
            {
                var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "UserId")?.Value;
                if (int.TryParse(userIdClaim, out var uid))
                {
                    IsParticipating = await _db.Participations.AnyAsync(p => p.InitiativeId == id && p.UserId == uid);
                    var myPart = await _db.Participations.FirstOrDefaultAsync(p => p.InitiativeId == id && p.UserId == uid);
                    MyLatestUpdate = myPart?.LatestUpdate;
                }
            }

            return Page();
        }

        public async Task<IActionResult> OnPostJoinAsync(int id)
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                return Challenge();
            }

            var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "UserId")?.Value;
            if (userIdClaim == null) return BadRequest();
            var uid = int.Parse(userIdClaim);

            // prevent duplicate
            var exists = await _db.Participations.AnyAsync(p => p.InitiativeId == id && p.UserId == uid);
            if (!exists)
            {
                _db.Participations.Add(new Participation { InitiativeId = id, UserId = uid, JoinedAt = DateTime.UtcNow });
                await _db.SaveChangesAsync();
            }

            return RedirectToPage(new { id });
        }

        public async Task<IActionResult> OnPostUnjoinAsync(int id)
        {
            if (!User.Identity?.IsAuthenticated ?? true) return Challenge();
            var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "UserId")?.Value;
            if (userIdClaim == null) return BadRequest();
            var uid = int.Parse(userIdClaim);

            var part = await _db.Participations.FirstOrDefaultAsync(p => p.InitiativeId == id && p.UserId == uid);
            if (part != null)
            {
                _db.Participations.Remove(part);
                await _db.SaveChangesAsync();
            }

            return RedirectToPage(new { id });
        }

        // Allow participants to submit update messages for their participation
        public async Task<IActionResult> OnPostUpdateAsync(int id, string update)
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                return Challenge();
            }

            if (string.IsNullOrWhiteSpace(update)) return BadRequest("Update cannot be empty.");

            var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "UserId")?.Value;
            if (userIdClaim == null) return BadRequest();
            var uid = int.Parse(userIdClaim);

            var participation = await _db.Participations.FirstOrDefaultAsync(p => p.InitiativeId == id && p.UserId == uid);
            if (participation == null) return BadRequest("You are not participating in this initiative.");

            participation.LatestUpdate = update.Trim();
            participation.UpdatedAt = DateTime.UtcNow;

            _db.Participations.Update(participation);
            await _db.SaveChangesAsync();

            return RedirectToPage(new { id });
        }
    }
}
