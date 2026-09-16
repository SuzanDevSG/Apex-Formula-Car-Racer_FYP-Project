namespace Apex_Formula.API.Models
{
    public class LeaderboardEntry
    {
        public int Id { get; set; }


        // Foreign Keys
        public int UserId { get; set; }
        public User User { get; set; } // Links to your User model

        public int RaceTrackId { get; set; }
        public RaceTrack RaceTrack { get; set; }

        public float BestLapTime { get; set; } // The lowest time is the winner
        public DateTime DateAchieved { get; set; }

        // For your Offline-First Sync: 
        // This helps the API know which device set the record
        public string DeviceId { get; set; }
    }
}
