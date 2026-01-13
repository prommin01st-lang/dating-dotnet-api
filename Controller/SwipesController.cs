using ChatBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ChatBackend.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class SwipesController : ControllerBase
    {
        private readonly ISwipeService _swipeService;

        public SwipesController(ISwipeService swipeService)
        {
            _swipeService = swipeService;
        }

        [HttpPost]
        public async Task<IActionResult> Swipe([FromBody] SwipeRequestDto swipeRequest)
        {
            var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

            if (string.IsNullOrEmpty(swipeRequest.TargetUserId)) return BadRequest("Target User ID is required");

            try
            {
                var match = await _swipeService.SwipeAsync(currentUserId, swipeRequest.TargetUserId, swipeRequest.IsLike);

                if (match != null)
                {
                    // It's a match!
                    return Ok(new { message = "It's a match!", matchId = match.Id, isMatch = true });
                }

                return Ok(new { message = "Swipe recorded", isMatch = false });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }

    public class SwipeRequestDto
    {
        public string TargetUserId { get; set; } = null!;
        public bool IsLike { get; set; }
    }
}
