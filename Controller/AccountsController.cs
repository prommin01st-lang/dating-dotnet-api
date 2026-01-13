using ChatBackend.Data;
using ChatBackend.Entities;
using ChatBackend.Models;
using ChatBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ChatBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AccountsController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ITokenService _tokenService;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IConfiguration _configuration;

        // Inject สิ่งที่เราต้องใช้
        public AccountsController(
            UserManager<ApplicationUser> userManager,
            ITokenService tokenService,
            RoleManager<IdentityRole> roleManager,
            IConfiguration configuration)
        {
            _userManager = userManager;
            _tokenService = tokenService;
            _roleManager = roleManager;
            _configuration = configuration;
        }

        // --- 1. Endpoint: [POST] api/accounts/register ---
        [HttpPost("register")]
        [AllowAnonymous] // อนุญาตให้ทุกคนเรียกได้
        public async Task<IActionResult> Register([FromBody] RegisterDto registerDto)
        {
            // ตรวจสอบว่า Email ซ้ำหรือไม่
            var existingUser = await _userManager.FindByEmailAsync(registerDto.Email);
            if (existingUser != null)
            {
                return BadRequest(new { message = "Email address is already in use." });
            }

            // สร้าง User object
            var user = new ApplicationUser
            {
                UserName = registerDto.Email,
                Email = registerDto.Email,
                FirstName = registerDto.FirstName,
                LastName = registerDto.LastName,
                PhoneNumber = registerDto.PhoneNumber,
                DateOfBirth = registerDto.DateOfBirth, // New
                Gender = registerDto.Gender,           // New
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            // สร้าง User ใน DB
            var result = await _userManager.CreateAsync(user, registerDto.Password);
            if (!result.Succeeded)
            {
                return BadRequest(result.Errors);
            }

            // *** กำหนด Role "User" เป็นค่าเริ่มต้น ***
            // (เราจะมั่นใจว่า Role นี้มีอยู่ จากไฟล์ SeedData.cs)
            await _userManager.AddToRoleAsync(user, "User");

            // --- สร้าง Token (เหมือนตอน Login) ---
            var authResponse = await GenerateAuthResponse(user);
            return Ok(new { authResponse });
        }

        // --- 2. Endpoint: [POST] api/accounts/login ---
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginDto loginDto)
        {
            // ค้นหา User (ต้อง Include Photos มาด้วย)
            var user = await _userManager.Users
                .Include(u => u.Photos)
                .FirstOrDefaultAsync(u => u.Email == loginDto.Email);

            if (user == null || !user.IsActive)
            {
                return Unauthorized(new { message = "Invalid email or password." });
            }

            // ตรวจสอบ Password
            var result = await _userManager.CheckPasswordAsync(user, loginDto.Password);
            if (!result)
            {
                return Unauthorized(new { message = "Invalid email or password." });
            }

            // --- สร้าง Token ---
            var authResponse = await GenerateAuthResponse(user);
            return Ok(new { authResponse });
        }

        [HttpPost("refresh")]
        [AllowAnonymous]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequestDto tokens)
        {
            string accessToken = tokens.AccessToken;
            string refreshToken = tokens.RefreshToken;

            var principal = _tokenService.GetPrincipalFromExpiredToken(accessToken);
            var userId = principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return BadRequest(new { message = "Invalid token." });
            }

            // ดึง User พร้อม Photos
            var user = await _userManager.Users
                .Include(u => u.Photos)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null ||
                user.RefreshToken != refreshToken ||
                user.RefreshTokenExpiryTime <= DateTime.UtcNow)
            {
                return BadRequest(new { message = "Invalid refresh token or token expired." });
            }

            var authResponse = await GenerateAuthResponse(user);
            return Ok(new { authResponse });
        }

        // ... RevokeToken (unchanged) ...
        [HttpPost("revoke")]
        [Authorize] 
        public async Task<IActionResult> RevokeToken()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await _userManager.FindByIdAsync(userId!);

            if (user == null) return BadRequest(new { message = "Invalid user." });

            user.RefreshToken = null;
            user.RefreshTokenExpiryTime = null;
            await _userManager.UpdateAsync(user);

            return Ok(new { message = "Token revoked successfully." });
        }

        // --- 3. Endpoint: [GET] api/accounts/me ---
        [HttpGet("me")]
        [Authorize] 
        public async Task<IActionResult> GetCurrentUser()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            // คำนวณอายุ
            var today = DateTime.Today;

            var user = await _userManager.Users
                .Include(u => u.Photos) // Include Photos
                .Where(u => u.Id == userId)
                .Select(u => new UserDto 
                {
                    Id = u.Id,
                    Email = u.Email!,
                    PhoneNumber = u.PhoneNumber,
                    FirstName = u.FirstName!,
                    LastName = u.LastName!,
                    ProfilePictureUrl = u.ProfilePictureUrl,
                    IsProfileHidden = u.IsProfileHidden,
                    Gender = u.Gender,
                    DateOfBirth = u.DateOfBirth,
                    Age = u.DateOfBirth.Year > 1 ? today.Year - u.DateOfBirth.Year : 0, // Approximate Age
                    Photos = u.Photos.OrderBy(p => p.OrderIndex).Select(p => new UserPhotoDto 
                    {
                        Id = p.Id,
                        Url = p.Url,
                        IsMain = p.IsMain,
                        OrderIndex = p.OrderIndex
                    }).ToList(),
                    Roles = new List<string>() 
                })
                .FirstOrDefaultAsync();

            if (user == null) return NotFound(new { message = "User not found." });

            // Fix Age calculation if birthday hasn't passed yet (Optional precision)
            if (user.DateOfBirth > DateTime.MinValue) 
            {
                 var age = today.Year - user.DateOfBirth.Year;
                 if (user.DateOfBirth.Date > today.AddYears(-age)) age--;
                 user.Age = age;
            }

            // ดึง Role
            // Note: Since we projected to DTO, we can't easily get roles in the same query with Identity 
            // without complex joins, so Fetching roles separately is standard or using Claims.
            var appUser = await _userManager.FindByIdAsync(user.Id);
            user.Roles = await _userManager.GetRolesAsync(appUser!);

            return Ok(user);
        }


        // --- 4. (Helper Method) สร้าง Token Response ---
        private async Task<AuthResponseDto> GenerateAuthResponse(ApplicationUser user)
        {
            var accessToken = await _tokenService.CreateAccessToken(user);
            var refreshToken = _tokenService.CreateRefreshToken();

            user.RefreshToken = refreshToken;
            var expireDays = _configuration.GetValue<int>("JWT:ExpireDays", 7);
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(expireDays);
            await _userManager.UpdateAsync(user);

            var roles = await _userManager.GetRolesAsync(user);

            // Calculate Age
            var today = DateTime.Today;
            var age = 0;
            if (user.DateOfBirth.Year > 1) {
                age = today.Year - user.DateOfBirth.Year;
                if (user.DateOfBirth.Date > today.AddYears(-age)) age--;
            }

            var userDto = new UserDto
            {
                Id = user.Id,
                Email = user.Email!,
                PhoneNumber = user.PhoneNumber,
                FirstName = user.FirstName!,
                LastName = user.LastName!,
                ProfilePictureUrl = user.ProfilePictureUrl,
                IsProfileHidden = user.IsProfileHidden,
                Gender = user.Gender,
                DateOfBirth = user.DateOfBirth,
                Age = age,
                Photos = user.Photos?.OrderBy(p => p.OrderIndex).Select(p => new UserPhotoDto { 
                    Id = p.Id,
                    Url = p.Url,
                    IsMain = p.IsMain,
                    OrderIndex = p.OrderIndex
                }).ToList() ?? new List<UserPhotoDto>(),
                Roles = roles
            };

            return new AuthResponseDto
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                User = userDto
            };
        }
    }
}