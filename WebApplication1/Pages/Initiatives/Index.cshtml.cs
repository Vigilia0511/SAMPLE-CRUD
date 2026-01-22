using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;
using System.Linq;
using Microsoft.AspNetCore.Mvc;

namespace WebApplication1.Pages.Initiatives
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        public IndexModel(ApplicationDbContext db) => _db = db;

        public IList<InitiativeView> Initiatives { get; set; } = new List<InitiativeView>();

        public record InitiativeView(Initiative Initiative, int ParticipantCount, bool IsParticipating);

        public async Task OnGetAsync()
        {
            var initiatives = await _db.Initiatives.AsNoTracking().OrderBy(i => i.StartDate).ToListAsync();

            // build participant counts
            var initiativeIds = initiatives.Select(i => i.Id).ToList();
            var counts = await _db.Participations
                .Where(p => initiativeIds.Contains(p.InitiativeId))
                .GroupBy(p => p.InitiativeId)
                .Select(g => new { Id = g.Key, Count = g.Count() })
                .ToListAsync();

            var countsDict = counts.ToDictionary(x => x.Id, x => x.Count);

            int? currentUserId = null;
            if (User.Identity?.IsAuthenticated == true)
            {
                var uid = User.Claims.FirstOrDefault(c => c.Type == "UserId")?.Value;
                if (int.TryParse(uid, out var parsed)) currentUserId = parsed;
            }

            var userParticipations = new HashSet<int>();
            if (currentUserId != null)
            {
                var list = await _db.Participations
                    .Where(p => p.UserId == currentUserId && initiativeIds.Contains(p.InitiativeId))
                    .Select(p => p.InitiativeId)
                    .ToListAsync();

                userParticipations = list.ToHashSet();
            }

            Initiatives = initiatives.Select(i => new InitiativeView(
                i,
                countsDict.TryGetValue(i.Id, out var c) ? c : 0,
                currentUserId != null && userParticipations.Contains(i.Id)
            )).ToList();
        }

        public async Task<IActionResult> OnPostJoinAsync(int id)
        {
            if (!User.Identity?.IsAuthenticated ?? true) return Challenge();

            var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "UserId")?.Value;
            if (userIdClaim == null) return BadRequest();
            var uid = int.Parse(userIdClaim);

            var exists = await _db.Participations.AnyAsync(p => p.InitiativeId == id && p.UserId == uid);
            if (!exists)
            {
                _db.Participations.Add(new Participation { InitiativeId = id, UserId = uid, JoinedAt = DateTime.UtcNow });
                await _db.SaveChangesAsync();
            }

            return RedirectToPage();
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

            return RedirectToPage();
        }
    }
}
