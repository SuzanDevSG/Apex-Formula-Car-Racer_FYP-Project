using System;

namespace Apex_Formula.API.Models
{
    public class PerformanceData
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int RaceTrackId { get; set; } // Which track this data is from

        // Data points for your Machine Learning model
        public float AverageSpeed { get; set; }
        public int CollisionCount { get; set; }
        public float DistanceToLeadingAI { get; set; }

        public DateTime RecordedAt { get; set; }

        // Navigation properties
        public User User { get; set; }
        public RaceTrack RaceTrack { get; set; }
    }
}