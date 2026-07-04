using Microsoft.EntityFrameworkCore;
using SteamMatchMaker.Models;

namespace SteamMatchMaker.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Game> Games { get; set; }
        public DbSet<UserGamePreference> UserGamePreferences { get; set; }
    }
}