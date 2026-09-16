namespace Apex_Formula.API.Dtos
{
    public class PlayerRankDto
    {
        public int Rank { get; set; }
        public float BestLapTime { get; set; }
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
    }
}
