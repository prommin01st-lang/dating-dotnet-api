using ChatBackend.Helpers;
using ChatBackend.Models;
using ChatBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ChatBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpGet]
        public async Task<IActionResult> GetUsers([FromQuery] PaginationParams paginationParams)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var users = await _userService.GetUsersAsync(paginationParams, currentUserId);
            
            Response.Headers.Append("X-Pagination", 
                System.Text.Json.JsonSerializer.Serialize(new { 
                    users.CurrentPage, users.TotalPages, users.PageSize, users.TotalCount 
                }));

            return Ok(users);
        }

        // Phase 2: Discovery Endpoint
        [HttpGet("discovery")]
        public async Task<IActionResult> GetDiscoveryUsers(
            [FromQuery] PaginationParams paginationParams,
            [FromQuery] string? genderPreference,
            [FromQuery] int minAge = 0,
            [FromQuery] int maxAge = 0)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var users = await _userService.GetDiscoveryUsersAsync(paginationParams, currentUserId!, genderPreference, minAge, maxAge);
            
            Response.Headers.Append("X-Pagination", 
                System.Text.Json.JsonSerializer.Serialize(new { 
                    users.CurrentPage, users.TotalPages, users.PageSize, users.TotalCount 
                }));

            return Ok(users);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetUserById(string id)
        {
            var user = await _userService.GetUserByIdAsync(id);
            if (user == null) return NotFound(new { message = "User not found." });

            var roles = await _userService.GetUserRolesAsync(user.Id);

            var userDto = new UserDto
            {
                Id = user.Id,
                Email = user.Email!,
                FirstName = user.FirstName ?? "Unknown",
                LastName = user.LastName ?? "User",
                ProfilePictureUrl = user.ProfilePictureUrl,
                Roles = roles,
                Photos = user.Photos.OrderBy(p => p.OrderIndex).Select(p => new UserPhotoDto
                {
                    Id = p.Id,
                    Url = p.Url,
                    IsMain = p.IsMain,
                    OrderIndex = p.OrderIndex
                }).ToList()
            };

            return Ok(userDto);
        }


        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile([FromForm] UserUpdateDto userUpdateDto)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isAdmin = User.IsInRole("Admin");

            try
            {
                var user = await _userService.UpdateUserAsync(currentUserId!, userUpdateDto, currentUserId!, isAdmin);
                if (user == null) return NotFound();

                // Map to UserDto to avoid exposing sensitive data
                var userDto = new UserDto
                {
                    Id = user.Id,
                    Email = user.Email!,
                    FirstName = user.FirstName ?? "Unknown",
                    LastName = user.LastName ?? "User",
                    ProfilePictureUrl = user.ProfilePictureUrl,
                    Gender = user.Gender,
                    DateOfBirth = user.DateOfBirth,
                    Introduction = user.Introduction, // Added introduction if available in DTO
                    Roles = await _userService.GetUserRolesAsync(user.Id),
                    Photos = user.Photos.OrderBy(p => p.OrderIndex).Select(p => new UserPhotoDto
                    {
                        Id = p.Id,
                        Url = p.Url,
                        IsMain = p.IsMain,
                        OrderIndex = p.OrderIndex
                    }).ToList()
                };

                return Ok(userDto);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteUser(string id, [FromQuery] bool hardDelete = false)
        {
            bool success;
            if (hardDelete)
            {
                success = await _userService.HardDeleteUserAsync(id);
            }
            else
            {
                success = await _userService.SoftDeleteUserAsync(id);
            }

            if (!success) return NotFound();
            return NoContent();
        }

        [HttpPost("photos")]
        public async Task<IActionResult> UploadPhoto(IFormFile file, [FromForm] int? index)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (file == null || file.Length == 0) return BadRequest("No file uploaded.");

            try
            {
                var photo = await _userService.UploadPhotoAsync(currentUserId!, file, index);
                return Ok(new { photo.Id, photo.Url, photo.OrderIndex, photo.IsMain });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpDelete("photos/{photoId}")]
        public async Task<IActionResult> DeletePhoto(int photoId)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var success = await _userService.DeletePhotoAsync(currentUserId!, photoId);
            if (!success) return NotFound();
            return NoContent();
        }

        [HttpPut("photos/{photoId}/move")]
        public async Task<IActionResult> MovePhoto(int photoId, [FromForm] int newIndex)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var success = await _userService.MovePhotoAsync(currentUserId!, photoId, newIndex);
            
            if (!success) return NotFound();
            return Ok(new { Message = "Photo moved successfully." });
        }




        [HttpGet("{id}/roles")]
        public async Task<IActionResult> GetUserRoles(string id)
        {
            // Allow Admin or Self
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!User.IsInRole("Admin") && currentUserId != id)
            {
                return Forbid();
            }

            var roles = await _userService.GetUserRolesAsync(id);
            return Ok(roles);
        }

        [HttpPost("{id}/roles")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AssignRole(string id, [FromBody] RoleAssignmentDto roleDto)
        {
            var success = await _userService.AssignRoleAsync(id, roleDto.RoleName);
            if (!success) return BadRequest("Failed to assign role. Role might not exist or user not found.");
            return Ok(new { Message = $"Role '{roleDto.RoleName}' assigned successfully." });
        }

        [HttpDelete("{id}/roles/{roleName}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> RemoveRole(string id, string roleName)
        {
            var success = await _userService.RemoveRoleAsync(id, roleName);
            if (!success) return BadRequest("Failed to remove role.");
            return Ok(new { Message = $"Role '{roleName}' removed successfully." });
        }

        [HttpPatch("location")]
        public async Task<IActionResult> UpdateLocation([FromBody] LocationUpdateDto dto)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var success = await _userService.UpdateLocationAsync(currentUserId!, dto.Latitude, dto.Longitude);
            
            if (!success) return NotFound();
            return NoContent(); // 204 - Silent success
        }
    }
}