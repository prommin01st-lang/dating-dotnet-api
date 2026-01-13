using ChatBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ChatBackend.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class MatchesController : ControllerBase
    {
        private readonly IMatchService _matchService;
        private readonly ILogger<MatchesController> _logger;

        public MatchesController(IMatchService matchService, ILogger<MatchesController> logger)
        {
            _matchService = matchService;
            _logger = logger;
        }

        // GET /api/matches - Get all matched users
        [HttpGet]
        public async Task<IActionResult> GetMatches()
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (currentUserId == null) return Unauthorized();

            try
            {
                var matches = await _matchService.GetMatchesAsync(currentUserId);
                return Ok(matches);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting matches");
                return StatusCode(500, "Internal server error");
            }
        }

        // DELETE /api/matches/{id} - Unmatch
        [HttpDelete("{id}")]
        public async Task<IActionResult> Unmatch(int id)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (currentUserId == null) return Unauthorized();

            try
            {
                var success = await _matchService.UnmatchAsync(id, currentUserId);
                if (!success) return NotFound("Match not found");

                return Ok(new { message = "Unmatched successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error unmatching");
                return StatusCode(500, "Internal server error");
            }
        }

        // POST /api/matches/{id}/block - Block user
        [HttpPost("{id}/block")]
        public async Task<IActionResult> BlockUser(int id)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (currentUserId == null) return Unauthorized();

            try
            {
                var success = await _matchService.BlockUserAsync(id, currentUserId);
                if (!success) return NotFound("Match not found");

                return Ok(new { message = "User blocked successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error blocking user");
                return StatusCode(500, "Internal server error");
            }
        }
    }
}
