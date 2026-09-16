namespace Apex_Formula.API.Models
{
    public class RaceTrack
    {
        public int Id { get; set; }
        public string Name { get; set; } // e.g., "Himalayan Drift", "Kathmandu Circuit"
        public string Difficulty { get; set; } // Easy, Medium, Hard

        // Relationship: One track has many leaderboard entries
        public List<LeaderboardEntry> LeaderboardEntries { get; set; }
    }
}
