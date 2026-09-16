namespace Apex_Formula.API.Dtos
{
    public class GetLeaderboardRequestDto
    {
        public int RaceTrackId { get; set; }
        public int Limit { get; set; } = 50;
        public int Offset { get; set; } = 0;
    }
}
