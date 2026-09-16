namespace Apex_Formula.API.Models
{
    public class LapTime
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public User User { get; set; } 
        public int LevelId { get; set; }
        public float TimeInSeconds { get; set; }
        public DateTime DateRecorded { get; set; }

    }
}
