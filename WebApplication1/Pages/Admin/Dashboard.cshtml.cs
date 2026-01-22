using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Pages.Admin
{
    [Authorize(Roles = "Admin")]
    public class DashboardModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        public DashboardModel(ApplicationDbContext db) => _db = db;

        public int TotalUsers { get; set; }
        public int TotalMembers { get; set; }
        public int TotalInitiatives { get; set; }
        public int TotalParticipations { get; set; }

        public List<RecentInitiativeView> RecentInitiatives { get; set; } = new List<RecentInitiativeView>();

        public async Task OnGetAsync()
        {
            TotalUsers = await _db.Users.CountAsync();
            TotalMembers = await _db.People.CountAsync();
            TotalInitiatives = await _db.Initiatives.CountAsync();
            TotalParticipations = await _db.Participations.CountAsync();

            RecentInitiatives = await _db.Initiatives
                .OrderByDescending(i => i.StartDate)
                .Take(10)
                .Select(i => new RecentInitiativeView
                {
                    Id = i.Id,
                    Title = i.Title,
                    StartDate = i.StartDate,
                    Status = i.Status,
                    ParticipantCount = _db.Participations.Count(p => p.InitiativeId == i.Id)
                }).ToListAsync();
        }

        public class RecentInitiativeView
        {
            public int Id { get; set; }
            public string Title { get; set; } = null!;
            public DateTime StartDate { get; set; }
            public string Status { get; set; } = null!;
            public int ParticipantCount { get; set; }
        }
    }
}
