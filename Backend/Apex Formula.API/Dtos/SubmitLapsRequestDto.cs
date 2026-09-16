using System.Collections.Generic;

namespace Apex_Formula.API.Dtos
{
    /// <summary>
    /// Wrapper for batch lap uploads. Unity's JsonUtility cannot serialize
    /// a top-level array, so the client posts a JSON object with a "laps" field.
    /// </summary>
    public class SubmitLapsRequestDto
    {
        public List<SubmitLapDto> Laps { get; set; } = new List<SubmitLapDto>();
    }
}
