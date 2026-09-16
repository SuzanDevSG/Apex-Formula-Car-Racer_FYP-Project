using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Apex_Formula.API.Data;
using Apex_Formula.API.Dtos;
using Apex_Formula.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Apex_Formula.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class LeaderboardController : ControllerBase
    {
        private readonly AppDbContext dbContext;

        public LeaderboardController(AppDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        [HttpPost("submit")]
        public async Task<IActionResult> SubmitLap([FromBody] SubmitLapDto dto)
        {
            if (dto == null)
                return BadRequest("Invalid payload");

            var userId = GetUserIdFor(dto);
            await RecordLapAsync(dto, userId);
            await dbContext.SaveChangesAsync();

            return Ok(new { success = true });
        }

        /// <summary>
        /// Offline-first batch upload. Accepts a list of lap records and persists them
        /// all in one transaction, updating the leaderboard bests. The authenticated
        /// user is taken from the JWT, not the payload.
        /// </summary>
        [HttpPost("upload")]
        public async Task<IActionResult> UploadLaps([FromBody] SubmitLapsRequestDto request)
        {
            if (request?.Laps == null || request.Laps.Count == 0)
                return BadRequest("No laps provided");

            int processed = 0;
            foreach (var dto in request.Laps)
            {
                if (dto == null || dto.RaceTrackId <= 0 || dto.TimeInSeconds <= 0f)
                    continue; // skip malformed records so one bad entry doesn't block the batch

                var userId = GetUserIdFor(dto);
                await RecordLapAsync(dto, userId);
                processed++;
            }

            if (processed == 0)
                return BadRequest("No valid laps to process");

            await dbContext.SaveChangesAsync();

            return Ok(new { success = true, processed });
        }

        /// <summary>
        /// Adds a LapTime row and upserts the user's best LeaderboardEntry for the track.
        /// Does not call SaveChangesAsync so batch calls can persist once.
        /// </summary>
        private async Task RecordLapAsync(SubmitLapDto dto, int userId)
        {
            dbContext.LapTimes.Add(new LapTime
            {
                UserId = userId,
                LevelId = dto.RaceTrackId,
                TimeInSeconds = dto.TimeInSeconds,
                DateRecorded = DateTime.UtcNow
            });

            var existing = await dbContext.LeaderboardEntries
                .FirstOrDefaultAsync(x => x.UserId == userId && x.RaceTrackId == dto.RaceTrackId);

            if (existing == null)
            {
                dbContext.LeaderboardEntries.Add(new LeaderboardEntry
                {
                    UserId = userId,
                    RaceTrackId = dto.RaceTrackId,
                    BestLapTime = dto.TimeInSeconds,
                    DateAchieved = DateTime.UtcNow,
                    DeviceId = dto.DeviceId
                });
            }
            else if (dto.TimeInSeconds < existing.BestLapTime)
            {
                existing.BestLapTime = dto.TimeInSeconds;
                existing.DateAchieved = DateTime.UtcNow;
                existing.DeviceId = dto.DeviceId;
                dbContext.LeaderboardEntries.Update(existing);
            }
        }

        /// <summary>
        /// The authenticated user id from the JWT (authoritative), falling back to the
        /// DTO value only if the claim is somehow missing.
        /// </summary>
        private int GetUserIdFor(SubmitLapDto dto)
        {
            var sub = User.FindFirst(c => c.Type == JwtRegisteredClaimNames.Sub || c.Type == ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(sub, out var id) && id > 0 ? id : dto.UserId;
        }

        [HttpGet]
        public async Task<IActionResult> GetLeaderboard([FromQuery] int raceTrackId, [FromQuery] int limit = 50, [FromQuery] int offset = 0)
        {
            if (raceTrackId <= 0)
                return BadRequest("raceTrackId is required");

            var query = dbContext.LeaderboardEntries
                .Include(e => e.User)
                .Where(e => e.RaceTrackId == raceTrackId)
                .OrderBy(e => e.BestLapTime); // lower is better

            var total = await query.CountAsync();

            var items = await query
                .Skip(offset)
                .Take(limit)
                .ToListAsync();

            var result = new List<LeaderboardEntryDto>();
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                result.Add(new LeaderboardEntryDto
                {
                    Rank = offset + i + 1,
                    UserId = item.UserId,
                    Username = item.User?.Username ?? string.Empty,
                    BestLapTime = item.BestLapTime,
                    DateAchieved = item.DateAchieved
                });
            }

            return Ok(new { total, items = result });
        }

        [HttpGet("player/{userId}")]
        public async Task<IActionResult> GetPlayerRank(int userId, [FromQuery] int raceTrackId)
        {
            if (raceTrackId <= 0)
                return BadRequest("raceTrackId is required");

            var entry = await dbContext.LeaderboardEntries
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.UserId == userId && e.RaceTrackId == raceTrackId);

            if (entry == null)
                return NotFound();

            var betterCount = await dbContext.LeaderboardEntries
                .Where(e => e.RaceTrackId == raceTrackId && e.BestLapTime < entry.BestLapTime)
                .CountAsync();

            var rank = betterCount + 1;

            var dto = new PlayerRankDto
            {
                Rank = rank,
                BestLapTime = entry.BestLapTime,
                UserId = entry.UserId,
                Username = entry.User?.Username ?? string.Empty
            };

            return Ok(dto);
        }
    }
}
