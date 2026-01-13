using ChatBackend.Entities;
using ChatBackend.Helpers;
using ChatBackend.Models;
using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ChatBackend.Services
{
    public interface IUserService
    {
        Task<PagedList<ParticipantDto>> GetUsersAsync(PaginationParams paginationParams, string? currentUserId);
        Task<ApplicationUser?> GetUserByIdAsync(string userId);
        Task<ApplicationUser?> UpdateUserAsync(string userId, UserUpdateDto userUpdateDto, string currentUserId, bool isAdmin);
        Task<ApplicationUser?> UpdateUserWithPhotosAsync(string userId, UserUpdateWithPhotosDto userUpdateDto, string currentUserId, bool isAdmin);
        Task<bool> SoftDeleteUserAsync(string userId);
        Task<bool> HardDeleteUserAsync(string userId);
        Task<UserPhoto> UploadPhotoAsync(string userId, IFormFile file, int? orderIndex = null);
        Task<bool> DeletePhotoAsync(string userId, int photoId);
        Task<bool> MovePhotoAsync(string userId, int photoId, int newIndex);
        
        // Role Management
        Task<IList<string>> GetUserRolesAsync(string userId);
        Task<bool> AssignRoleAsync(string userId, string roleName);
        Task<bool> RemoveRoleAsync(string userId, string roleName);

        // Location
        Task<bool> UpdateLocationAsync(string userId, double latitude, double longitude);

        // Discovery (Phase 2)
        Task<PagedList<DiscoveryUserDto>> GetDiscoveryUsersAsync(PaginationParams paginationParams, string currentUserId, string? genderPreference, int minAge, int maxAge);
    }
}