using System;

namespace Apex_Formula.API.Dtos
{
    public class LeaderboardEntryDto
    {
        public int Rank { get; set; }
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public float BestLapTime { get; set; }
        public DateTime DateAchieved { get; set; }
    }
}
