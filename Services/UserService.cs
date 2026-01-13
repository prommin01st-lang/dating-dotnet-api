using ChatBackend.Data;
using ChatBackend.Entities;
using ChatBackend.Helpers;
using ChatBackend.Models;
using ChatBackend.Services.FileStorage;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Formats.Jpeg;

namespace ChatBackend.Services
{
    public class UserService : IUserService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IFileStorageService _fileStorageService;
        private readonly ApplicationDbContext _context; // New

        public UserService(UserManager<ApplicationUser> userManager, IFileStorageService fileStorageService, ApplicationDbContext context)
        {
            _userManager = userManager;
            _fileStorageService = fileStorageService;
            _context = context;
        }

        // 1. Get All Users (Pagination + Search)
        public async Task<PagedList<ParticipantDto>> GetUsersAsync(PaginationParams paginationParams, string? currentUserId)
        {
            var query = _userManager.Users.AsQueryable();

            // Filter out Soft Deleted users
            query = query.Where(u => !u.IsDeleted);

            // Search Logic
            if (!string.IsNullOrEmpty(paginationParams.SearchTerm))
            {
                var term = paginationParams.SearchTerm.ToLower();
                query = query.Where(u => 
                    (u.Email != null && u.Email.ToLower().Contains(term)) ||
                    (u.FirstName != null && u.FirstName.ToLower().Contains(term)) ||
                    (u.LastName != null && u.LastName.ToLower().Contains(term)));
            }

            // Exclude current user (optional, depend on requirement)
            if (!string.IsNullOrEmpty(currentUserId))
            {
                query = query.Where(u => u.Id != currentUserId);
            }

            // Project to DTO
            var projectedQuery = query.Select(u => new ParticipantDto
            {
                Id = u.Id,
                Email = u.Email!,
                FirstName = u.FirstName ?? "Unknown",
                LastName = u.LastName ?? "User",
                ProfilePictureUrl = u.ProfilePictureUrl
            }).OrderBy(u => u.Email);

            // Pagination using Helper
            return await PagedList<ParticipantDto>.CreateAsync(
                projectedQuery, 
                paginationParams.PageNumber, 
                paginationParams.PageSize);
        }

        // 2. Get Single User
        public async Task<ApplicationUser?> GetUserByIdAsync(string userId)
        {
             // Allow getting deleted user? If no -> .Where(u => !u.IsDeleted)
             return await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted);
        }

        // 3. Update User
        public async Task<ApplicationUser?> UpdateUserAsync(string userId, UserUpdateDto userUpdateDto, string currentUserId, bool isAdmin)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null || user.IsDeleted) return null;

            // Authorization Check: Only Admin or Owner can update
            if (!isAdmin && user.Id != currentUserId)
            {
                throw new UnauthorizedAccessException("You can only update your own profile.");
            }

            user.FirstName = userUpdateDto.FirstName ?? user.FirstName;
            user.LastName = userUpdateDto.LastName ?? user.LastName;
            user.PhoneNumber = userUpdateDto.PhoneNumber ?? user.PhoneNumber;
            
            if (userUpdateDto.IsProfileHidden.HasValue) user.IsProfileHidden = userUpdateDto.IsProfileHidden.Value;

            user.City = userUpdateDto.City ?? user.City;
            user.Country = userUpdateDto.Country ?? user.Country;
            user.Introduction = userUpdateDto.Introduction ?? user.Introduction;

            // Map Preferences
            if (!string.IsNullOrEmpty(userUpdateDto.LookingFor)) user.LookingFor = userUpdateDto.LookingFor;
            if (userUpdateDto.MinAgePreference.HasValue) user.MinAgePreference = userUpdateDto.MinAgePreference.Value;
            if (userUpdateDto.MaxAgePreference.HasValue) user.MaxAgePreference = userUpdateDto.MaxAgePreference.Value;
            if (userUpdateDto.MaxDistancePreference.HasValue) user.MaxDistancePreference = userUpdateDto.MaxDistancePreference.Value;
            
            if (userUpdateDto.Latitude.HasValue) user.Latitude = userUpdateDto.Latitude.Value;
            if (userUpdateDto.Longitude.HasValue) user.Longitude = userUpdateDto.Longitude.Value;
            if (userUpdateDto.Latitude.HasValue || userUpdateDto.Longitude.HasValue) user.LocationLastUpdated = DateTime.UtcNow;

            var result = await _userManager.UpdateAsync(user);
            return result.Succeeded ? user : null;
        }

        public async Task<ApplicationUser?> UpdateUserWithPhotosAsync(string userId, UserUpdateWithPhotosDto userUpdateDto, string currentUserId, bool isAdmin)
        {
            // 1. Update text fields first
            var user = await UpdateUserAsync(userId, userUpdateDto, currentUserId, isAdmin);
            if (user == null) return null;

            // 2. Handle Photo Reordering (Existing Photos)
            if (!string.IsNullOrEmpty(userUpdateDto.PhotoOrderJson))
            {
                try 
                {
                    var photoOrder = System.Text.Json.JsonSerializer.Deserialize<Dictionary<int, int>>(userUpdateDto.PhotoOrderJson);
                    if (photoOrder != null) 
                    {
                         var userPhotos = await _context.UserPhotos.Where(p => p.UserId == userId).ToListAsync();
                         foreach (var photo in userPhotos)
                         {
                             if (photoOrder.ContainsKey(photo.Id))
                             {
                                 var newIndex = photoOrder[photo.Id];
                                 photo.OrderIndex = newIndex;
                             }
                         }
                         
                         // Sync Main Status and Profile Pic
                         var allPhotos = userPhotos.OrderBy(p => p.OrderIndex).ToList();
                         for (int i = 0; i < allPhotos.Count; i++)
                         {
                             allPhotos[i].IsMain = (i == 0);
                         }
                         user.ProfilePictureUrl = allPhotos.FirstOrDefault(p => p.IsMain)?.Url;
                    }
                }
                catch (Exception) { /* Handle or log */ }
            }

            // 3. Handle New Photos
            if (userUpdateDto.Photos != null && userUpdateDto.Photos.Count > 0)
            {
                // Check limit
                var currentPhotoCount = await _context.UserPhotos.CountAsync(p => p.UserId == userId);
                if (currentPhotoCount + userUpdateDto.Photos.Count > 9)
                {
                    throw new InvalidOperationException($"Cannot upload {userUpdateDto.Photos.Count} photos. You already have {currentPhotoCount}. Limit is 9.");
                }

                // Get current max index (including just updated ones in memory tracker if EF tracks it, but DB values are safer or assume OrderIndex updated in memory object is valid)
                // Since we haven't saved, we should inspect the in-memory entities or just query MAX again but that might read old DB values.
                // Best to look at context's tracked entities or just calculate.
                // Simplified: Calculate max from DB + any in-memory updates we just did.
                // Actually, since we updated entities in step 2, EF Context knows the new values.
                // However, `MaxAsync` runs on DB. It won't see Step 2 changes until SaveChanges.
                
                // Let's Save changes for Step 2 first (Reordering) to be safe for Index calculation, or calculate in memory.
                await _context.SaveChangesAsync(); 

                var currentMaxIndex = await _context.UserPhotos
                    .Where(p => p.UserId == userId)
                    .MaxAsync(p => (int?)p.OrderIndex) ?? -1;

                foreach (var file in userUpdateDto.Photos)
                {
                    await UploadAdditionalPhotoAsync(user, file, ++currentMaxIndex);
                }
            }
            else 
            {
                // If no new photos but we reordered, we still need to save.
                if (!string.IsNullOrEmpty(userUpdateDto.PhotoOrderJson))
                {
                    await _context.SaveChangesAsync();
                }
            }

            return user;
        }

        private async Task UploadAdditionalPhotoAsync(ApplicationUser user, IFormFile file, int orderIndex)
        {
             // 1. Validation (Max 5MB)
            const long maxFileSize = 5 * 1024 * 1024;
            if (file.Length > maxFileSize) throw new ArgumentException($"File {file.FileName} exceeds 5MB.");

             // 2. Generate unique filename
            var newFileName = $"profile-pics/{user.Id}-{Guid.NewGuid()}.jpg";

            // 3. Compress & Resize
            using var image = await SixLabors.ImageSharp.Image.LoadAsync(file.OpenReadStream());
             int maxWidth = 1024;
            if (image.Width > maxWidth)
            {
                 image.Mutate(x => x.Resize(new ResizeOptions { Size = new SixLabors.ImageSharp.Size(maxWidth, 0), Mode = ResizeMode.Max }));
            }

            using var outStream = new MemoryStream();
            await image.SaveAsJpegAsync(outStream, new SixLabors.ImageSharp.Formats.Jpeg.JpegEncoder { Quality = 75 });
            outStream.Position = 0;

            // 4. Upload
            var fileUrl = await _fileStorageService.UploadFileAsync(outStream, newFileName, "image/jpeg");

            // 5. Add to DB
            var photo = new UserPhoto
            {
                Url = fileUrl,
                IsMain = false, // Bulk uploaded are not main by default unless logic changes
                UserId = user.Id,
                OrderIndex = orderIndex
            };
            _context.UserPhotos.Add(photo);
            await _context.SaveChangesAsync();
        }

        // 4. Soft Delete
        public async Task<bool> SoftDeleteUserAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return false;

            user.IsDeleted = true;
            user.IsActive = false; // Optional: Deactivate login as well

            var result = await _userManager.UpdateAsync(user);
            return result.Succeeded;
        }

        public async Task<bool> HardDeleteUserAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return false;

            var result = await _userManager.DeleteAsync(user);
            return result.Succeeded;
        }

        // 6. Photo Management (Tinder Style)
        public async Task<UserPhoto> UploadPhotoAsync(string userId, IFormFile file, int? orderIndex = null)
        {
            // 1. Validation (Max 5MB)
            const long maxFileSize = 5 * 1024 * 1024;
            if (file.Length > maxFileSize) throw new ArgumentException("File size exceeds 5MB.");
            
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            if (!allowedExtensions.Contains(Path.GetExtension(file.FileName).ToLower()))
                throw new ArgumentException("Invalid file type.");

            // 2. Check Limit
            var userPhotos = await _context.UserPhotos.Where(p => p.UserId == userId).OrderBy(p => p.OrderIndex).ToListAsync();
            if (userPhotos.Count >= 9) throw new InvalidOperationException("Maximum 9 photos reached.");

            // 3. Determine Order Index
            int finalIndex;
            if (orderIndex.HasValue)
            {
                // Shift existing photos
                foreach (var p in userPhotos)
                {
                    if (p.OrderIndex >= orderIndex.Value)
                    {
                        p.OrderIndex++;
                    }
                }
                finalIndex = orderIndex.Value;
            }
            else
            {
                finalIndex = userPhotos.Count > 0 ? userPhotos.Max(p => p.OrderIndex) + 1 : 0;
            }

            // 4. Process Image
            using var image = await SixLabors.ImageSharp.Image.LoadAsync(file.OpenReadStream());
            if (image.Width > 1024)
                image.Mutate(x => x.Resize(new ResizeOptions { Size = new SixLabors.ImageSharp.Size(1024, 0), Mode = ResizeMode.Max }));
            
            using var outStream = new MemoryStream();
            await image.SaveAsJpegAsync(outStream, new SixLabors.ImageSharp.Formats.Jpeg.JpegEncoder { Quality = 75 });
            outStream.Position = 0;

            var fileName = $"profile-pics/{userId}-{Guid.NewGuid()}.jpg";
            var fileUrl = await _fileStorageService.UploadFileAsync(outStream, fileName, "image/jpeg");

            // 5. Create Entity
            var photo = new UserPhoto
            {
                UserId = userId,
                Url = fileUrl,
                OrderIndex = finalIndex
                // IsMain will be updated in the sync block below
            };
            _context.UserPhotos.Add(photo);
            await _context.SaveChangesAsync(); 

            // 6. Sync all indices and Main status (Standard rule: Index 0 is Main)
            var allUserPhotos = await _context.UserPhotos
                .Where(p => p.UserId == userId)
                .OrderBy(p => p.OrderIndex)
                .ToListAsync();

            for (int i = 0; i < allUserPhotos.Count; i++)
            {
                allUserPhotos[i].OrderIndex = i;
                allUserPhotos[i].IsMain = (i == 0);
            }

            // 7. Update User Profile
            var userObj = await _userManager.FindByIdAsync(userId);
            if (userObj != null)
            {
                userObj.ProfilePictureUrl = allUserPhotos.FirstOrDefault(p => p.IsMain)?.Url;
                await _userManager.UpdateAsync(userObj);
            }

            await _context.SaveChangesAsync();

            return photo;
        }

        public async Task<bool> DeletePhotoAsync(string userId, int photoId)
        {
            var photo = await _context.UserPhotos.FirstOrDefaultAsync(p => p.Id == photoId && p.UserId == userId);
            if (photo == null) return false;

            // Remove from DB
            _context.UserPhotos.Remove(photo);

            // If it was main, the re-normalization loop below will pick a new main (Index 0) automatically.
            // If it wasn't main, the re-normalization ensures no gaps.

            // Re-normalize indices and sync IsMain
            // Note: Since we haven't saved Changes yet, the deleted photo is still in DB query unless we filter it out explicitly or Save first.
            // Let's Save deletion first to be clean.
            await _context.SaveChangesAsync();

            var remainingPhotos = await _context.UserPhotos
                .Where(p => p.UserId == userId)
                .OrderBy(p => p.OrderIndex)
                .ToListAsync();

            for (int i = 0; i < remainingPhotos.Count; i++)
            {
                remainingPhotos[i].OrderIndex = i;
                remainingPhotos[i].IsMain = (i == 0);
            }

            // Sync User Profile
            var userObj = await _userManager.FindByIdAsync(userId);
            if (userObj != null)
            {
                userObj.ProfilePictureUrl = remainingPhotos.FirstOrDefault(p => p.IsMain)?.Url;
                await _userManager.UpdateAsync(userObj);
            }

            await _context.SaveChangesAsync();
            return true;
        }



        public async Task<bool> MovePhotoAsync(string userId, int photoId, int newIndex)
        {
            var userPhotos = await _context.UserPhotos.Where(p => p.UserId == userId).OrderBy(p => p.OrderIndex).ToListAsync();
            var photoToMove = userPhotos.FirstOrDefault(p => p.Id == photoId);
            
            if (photoToMove == null) return false;

            // Remove from current position and insert into new position
            userPhotos.Remove(photoToMove);
            
            // Clamp newIndex
            if (newIndex < 0) newIndex = 0;
            if (newIndex > userPhotos.Count) newIndex = userPhotos.Count;

            userPhotos.Insert(newIndex, photoToMove);

            // Re-assign indices and determine main
            for (int i = 0; i < userPhotos.Count; i++)
            {
                userPhotos[i].OrderIndex = i;
                userPhotos[i].IsMain = (i == 0);
            }

            // Sync User Profile
            var user = await _userManager.FindByIdAsync(userId);
            if (user != null)
            {
                user.ProfilePictureUrl = userPhotos.FirstOrDefault(p => p.IsMain)?.Url;
                await _userManager.UpdateAsync(user);
            }

            await _context.SaveChangesAsync();
            return true;
        }

        // 7. Role Management
        public async Task<IList<string>> GetUserRolesAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return new List<string>();
            return await _userManager.GetRolesAsync(user);
        }

        public async Task<bool> AssignRoleAsync(string userId, string roleName)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return false;

            // Check if role exists (optional validation, but Identity handles it)
            // But we can just try adding
            var result = await _userManager.AddToRoleAsync(user, roleName);
            return result.Succeeded;
        }

        public async Task<bool> RemoveRoleAsync(string userId, string roleName)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return false;

            var result = await _userManager.RemoveFromRoleAsync(user, roleName);
            return result.Succeeded;
        }

        // 8. Discovery Logic
        public async Task<PagedList<DiscoveryUserDto>> GetDiscoveryUsersAsync(PaginationParams paginationParams, string currentUserId, string? genderPreference, int minAge, int maxAge)
        {
            // Start with DbContext to easily include filtering
            var query = _context.Users
                .Include(u => u.Photos)
                .AsQueryable();

            // 1. Get Current User Preferences if query params are not provided
            var currentUser = await _userManager.FindByIdAsync(currentUserId);
            var targetGender = genderPreference;
            var targetMinAge = minAge;
            var targetMaxAge = maxAge;

            if (currentUser != null)
            {
                if (string.IsNullOrEmpty(targetGender)) targetGender = currentUser.LookingFor;
                if (targetMinAge == 0) targetMinAge = currentUser.MinAgePreference;
                if (targetMaxAge == 0) targetMaxAge = currentUser.MaxAgePreference;
            }

            // 2. Base Filters
            query = query.Where(u => !u.IsDeleted && u.Id != currentUserId && !u.IsProfileHidden);

            // 3. Filter by Gender Preference (Case Insensitive)
            if (!string.IsNullOrEmpty(targetGender) && targetGender.ToLower() != "all")
            {
                var genderLower = targetGender.ToLower();
                query = query.Where(u => u.Gender != null && u.Gender.ToLower() == genderLower);
            }

            // 4. Filter by Age
            if (targetMinAge > 0 || targetMaxAge > 0)
            {
                var today = DateTime.UtcNow.Date; // Use UtcNow for PostgreSQL
                if (targetMaxAge == 0) targetMaxAge = 100; // Efficient default

                var minDateOfBirth = today.AddYears(-targetMaxAge - 1);
                var maxDateOfBirth = today.AddYears(-targetMinAge);

                query = query.Where(u => u.DateOfBirth >= minDateOfBirth && u.DateOfBirth <= maxDateOfBirth);
            }

            // 5. Filter by Distance (if current user has location)
            if (currentUser != null && currentUser.Latitude != 0 && currentUser.Longitude != 0)
            {
                var maxDistance = currentUser.MaxDistancePreference;
                if (maxDistance > 0)
                {
                    // Filter users who have location set
                    query = query.Where(u => u.Latitude != 0 && u.Longitude != 0);
                    
                    // Note: We can't use Haversine in SQL WHERE clause efficiently
                    // So we'll filter in-memory after projection
                    // For production, consider using PostGIS extension for spatial queries
                }
            }

            // 6. EXCLUDE users already swiped (non-expired swipes only)
            var activeSwipedUserIds = _context.Swipes
                .Where(s => s.LikerId == currentUserId 
                    && (s.ExpiresAt == null || s.ExpiresAt > DateTime.UtcNow))
                .Select(s => s.LikeeId);

            query = query.Where(u => !activeSwipedUserIds.Contains(u.Id));

            // 6. Project to DiscoveryUserDto with Rich Data
            var projectedQuery = query.Select(u => new DiscoveryUserDto
            {
                Id = u.Id,
                FirstName = u.FirstName ?? "Unknown",
                LastName = u.LastName ?? "User",
                Age = CalculateAge(u.DateOfBirth),
                Gender = u.Gender,
                Introduction = u.Introduction,
                City = u.City,
                Country = u.Country,
                Photos = u.Photos.OrderBy(p => p.OrderIndex).Select(p => new UserPhotoDto
                {
                    Id = p.Id,
                    Url = p.Url,
                    IsMain = p.IsMain,
                    OrderIndex = p.OrderIndex
                }).ToList(),
                DistanceKm = currentUser != null 
                    ? CalculateDistance(currentUser.Latitude, currentUser.Longitude, u.Latitude, u.Longitude)
                    : null
            });

            // 7. Materialize query first (ToListAsync) before distance filtering
            var allUsers = await projectedQuery.ToListAsync();

            // 8. Filter by Distance (Client-side evaluation)
            if (currentUser != null && currentUser.MaxDistancePreference > 0)
            {
                allUsers = allUsers
                    .Where(u => u.DistanceKm == null || u.DistanceKm <= currentUser.MaxDistancePreference)
                    .ToList();
            }

            // 9. Order and Paginate (Manual pagination for in-memory collection)
            var orderedUsers = allUsers.OrderBy(u => u.FirstName).ToList();
            
            var totalCount = orderedUsers.Count;
            var items = orderedUsers
                .Skip((paginationParams.PageNumber - 1) * paginationParams.PageSize)
                .Take(paginationParams.PageSize)
                .ToList();

            return new PagedList<DiscoveryUserDto>(items, totalCount, paginationParams.PageNumber, paginationParams.PageSize);
        }

        // Helper: Calculate Age from DateOfBirth
        private static int CalculateAge(DateTime dateOfBirth)
        {
            var today = DateTime.UtcNow;
            var age = today.Year - dateOfBirth.Year;
            if (dateOfBirth.Date > today.AddYears(-age)) age--;
            return age;
        }

        // Helper: Calculate Distance using Haversine Formula
        private static int? CalculateDistance(double lat1, double lon1, double lat2, double lon2)
        {
            if (lat1 == 0 || lon1 == 0 || lat2 == 0 || lon2 == 0) return null;
            
            const double R = 6371; // Earth radius in km
            var dLat = ToRadians(lat2 - lat1);
            var dLon = ToRadians(lon2 - lon1);
            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                    Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                    Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return (int)(R * c);
        }

        private static double ToRadians(double degrees) => degrees * Math.PI / 180;

        // 9. Location Update
        public async Task<bool> UpdateLocationAsync(string userId, double latitude, double longitude)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return false;

            user.Latitude = latitude;
            user.Longitude = longitude;
            user.LocationLastUpdated = DateTime.UtcNow;

            var result = await _userManager.UpdateAsync(user);
            return result.Succeeded;
        }

    }
}