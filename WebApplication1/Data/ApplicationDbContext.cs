using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Person> People { get; set; } = null!;

        // Users table for authentication
        public DbSet<User> Users { get; set; } = null!;

        // Initiatives and participations
        public DbSet<Initiative> Initiatives { get; set; } = null!;
        public DbSet<Participation> Participations { get; set; } = null!;
    }
}