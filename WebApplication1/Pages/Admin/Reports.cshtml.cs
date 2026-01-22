using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;

namespace WebApplication1.Pages.Admin
{
    [Authorize(Roles = "Admin")]
    public class ReportsModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        public ReportsModel(ApplicationDbContext db) => _db = db;

        public List<InitiativeStat> InitiativeStats { get; set; } = new List<InitiativeStat>();

        public async Task OnGetAsync()
        {
            InitiativeStats = await _db.Initiatives
                .Select(i => new InitiativeStat
                {
                    InitiativeId = i.Id,
                    InitiativeTitle = i.Title,
                    Participants = _db.Participations.Count(p => p.InitiativeId == i.Id)
                }).ToListAsync();
        }

        public class InitiativeStat
        {
            public int InitiativeId { get; set; }
            public string InitiativeTitle { get; set; } = null!;
            public int Participants { get; set; }
        }
    }
}
