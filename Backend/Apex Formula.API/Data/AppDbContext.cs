using Apex_Formula.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Apex_Formula.API.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // These properties will become your PostgreSQL tables
        public DbSet<User> Users { get; set; }
        public DbSet<LapTime> LapTimes { get; set; }
        public DbSet<RaceTrack> RaceTracks { get; set; }
        public DbSet<LeaderboardEntry> LeaderboardEntries { get; set; }
        public DbSet<PerformanceData> AIPerformanceLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Seed your initial tracks for Phase 3 Level Design
            modelBuilder.Entity<RaceTrack>().HasData(
                new RaceTrack { Id = 1, Name = "Kathmandu Circuit", Difficulty = "Medium" },
                new RaceTrack { Id = 2, Name = "Himalayan Drift", Difficulty = "Hard" },
                new RaceTrack { Id = 3, Name = "Neon City Sprint", Difficulty = "Easy" }
            );
        }
    }
}
