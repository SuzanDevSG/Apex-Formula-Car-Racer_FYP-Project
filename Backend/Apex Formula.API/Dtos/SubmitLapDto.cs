namespace Apex_Formula.API.Dtos
{
    public class SubmitLapDto
    {
        public int UserId { get; set; }
        public int RaceTrackId { get; set; }
        public float TimeInSeconds { get; set; }
        public string? DeviceId { get; set; }
    }
}
