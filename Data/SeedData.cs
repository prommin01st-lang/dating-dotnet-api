using ChatBackend.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ChatBackend.Data
{
    /// <summary>
    /// คลาสสำหรับสร้างข้อมูลเริ่มต้น (เช่น Roles) ตอนที่แอปเริ่มทำงาน
    /// </summary>
    public static class SeedData
    {
        public static async Task Initialize(IServiceProvider serviceProvider)
        {
            // เราต้องใช้ RoleManager
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            string[] roleNames = { "Admin", "User" };

            foreach (var roleName in roleNames)
            {
                // ตรวจสอบว่า Role นี้มีอยู่แล้วหรือยัง
                var roleExists = await roleManager.RoleExistsAsync(roleName);
                if (!roleExists)
                {
                    // ถ้ายังไม่มี ให้สร้าง Role ใหม่
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }

            // สร้าง Admin User เริ่มต้น
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var adminEmail = "admin@admin.com";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            
            if (adminUser == null)
            {
                var newAdmin = new ApplicationUser 
                { 
                    UserName = adminEmail, // UserName required
                    Email = adminEmail,
                    FirstName = "Admin",
                    LastName = "System",
                    EmailConfirmed = true 
                };
                
                // create user with password
                var result = await userManager.CreateAsync(newAdmin, "AdminPassword123!");
                
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(newAdmin, "Admin");
                }
            }

            // Backfill Dating Profile for Existing Users (Fix Data)
            // Note: In production with many users, do this via SQL Script or separate Migration.
            var allUsers = userManager.Users.ToList();
            var random = new Random();
            var genders = new[] { "Male", "Female" };

            foreach (var user in allUsers)
            {
                bool needsUpdate = false;

                // 1. Fix DateOfBirth if default/invalid
                if (user.DateOfBirth == DateTime.MinValue || user.DateOfBirth.Year < 1920)
                {
                    // Random Age 20-35
                    int age = random.Next(20, 36); 
                    user.DateOfBirth = DateTime.UtcNow.AddYears(-age);
                    needsUpdate = true;
                }

                // 2. Fix Gender if missing
                if (string.IsNullOrEmpty(user.Gender))
                {
                    // Random Gender
                    user.Gender = genders[random.Next(genders.Length)];
                    needsUpdate = true;
                }

                if (needsUpdate)
                {
                    await userManager.UpdateAsync(user);
                }
            }

            // 3. Seed Random "Bot" Users for Testing
            
            // --- Uncomment below to delete all bots ---
            
            var botsToDelete = await userManager.Users.Where(u => u.UserName.StartsWith("bot")).ToListAsync();
            if (botsToDelete.Count > 0)
            {
               var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
               foreach (var bot in botsToDelete)
               {
                   // Create execution strategy for transaction
                   var strategy = context.Database.CreateExecutionStrategy();
                   await strategy.ExecuteAsync(async () => 
                   {
                        using var transaction = await context.Database.BeginTransactionAsync();
                        try 
                        {
                            // 1. Delete Swipes/Matches
                            var swipes = await context.Swipes.Where(s => s.LikerId == bot.Id || s.LikeeId == bot.Id).ToListAsync();
                            context.Swipes.RemoveRange(swipes);

                            var matches = await context.Matches.Where(m => m.User1Id == bot.Id || m.User2Id == bot.Id).ToListAsync();
                            context.Matches.RemoveRange(matches);
                            
                            // 2. Delete Photos
                            var photos = await context.UserPhotos.Where(p => p.UserId == bot.Id).ToListAsync();
                            context.UserPhotos.RemoveRange(photos);
                            
                            // 3. Delete Conversations/Messages (Optional if bots chatted)
                            // Clean up participants first
                            var participants = await context.ConversationParticipants.Where(p => p.ApplicationUserId == bot.Id).ToListAsync();
                            context.ConversationParticipants.RemoveRange(participants);

                            await context.SaveChangesAsync();
                            await transaction.CommitAsync();
                        }
                        catch
                        {
                            await transaction.RollbackAsync();
                            throw;
                        }
                   });

                   await userManager.DeleteAsync(bot);
               }
            }
            
            // ------------------------------------------

            // Criteria: 
            // - Name starts with "bot"
            // - Location within 1-50km of 13.75802766591185, 100.50210891387111
            

            // Generate bot code
            // --------------------

            var botCount = 50; // Generate 50 bots
            var centerLat = 13.75802766591185;
            var centerLon = 100.50210891387111;
            
            for (int i = 1; i <= botCount; i++)
            {
                var botEmail = $"bot{i}@test.com";
                var user = await userManager.FindByEmailAsync(botEmail);
                if (user == null)
                {
                    // Generate Random Location (1-50km)
                    var distanceKm = random.NextDouble() * 49 + 1; // 1 to 50 km
                    var angleRad = random.NextDouble() * 2 * Math.PI;

                    var latOffset = (distanceKm * Math.Cos(angleRad)) / 111.0;
                    var lonOffset = (distanceKm * Math.Sin(angleRad)) / (111.0 * Math.Cos(centerLat * Math.PI / 180.0));
                    
                    var gender = i % 2 == 0 ? "Female" : "Male";
                    // Using distinct images based on index to avoid duplicates if possible, or random
                    var profilePic = $"https://randomuser.me/api/portraits/{(gender == "Male" ? "men" : "women")}/{i % 99}.jpg";

                    var botUser = new ApplicationUser
                    {
                        UserName = botEmail,
                        Email = botEmail,
                        FirstName = $"Bot",
                        LastName = $"{i}",
                        EmailConfirmed = true,
                        DateOfBirth = DateTime.UtcNow.AddYears(-random.Next(18, 31)),
                        Gender = gender,
                        Latitude = centerLat + latOffset,
                        Longitude = centerLon + lonOffset,
                        LocationLastUpdated = DateTime.UtcNow,
                        Introduction = $"I am a test bot number {i}. I am located {distanceKm:F2} km away.",
                        LookingFor = "All",
                        MinAgePreference = 18,
                        MaxAgePreference = 99,
                        MaxDistancePreference = 100,
                        ProfilePictureUrl = profilePic
                    };

                    await userManager.CreateAsync(botUser, "BotPassword123!");
                    await userManager.AddToRoleAsync(botUser, "User");
                    user = botUser; // Assign for photos addition
                }
                
                // Add 3 Random Photos per bot if not exists
                if (user.Photos == null || !user.Photos.Any())
                {
                     // Random nature photos or similar from unsplash source/loremflickr
                     var photoUrls = new List<string>
                     {
                         $"https://loremflickr.com/800/800/travel,nature?random={i}1",
                         $"https://loremflickr.com/800/800/city,night?random={i}2",
                         $"https://loremflickr.com/800/800/food,cafe?random={i}3"
                     };
                     
                     var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
                     
                     var userEntry = context.Users.Include(u => u.Photos).FirstOrDefault(u => u.Id == user.Id);
                     if (userEntry != null && !userEntry.Photos.Any())
                     {
                         int order = 0;
                         foreach (var url in photoUrls)
                         {
                             userEntry.Photos.Add(new UserPhoto 
                             { 
                                 Url = url, 
                                 IsMain = false, 
                                 OrderIndex = order++,
                                 PublicId = $"bot-{i}-photo-{order}"
                             });
                         }
                         await context.SaveChangesAsync();
                     }
                }

                // --- 4. Special Seed: Bots Like User "e998c393-e16a-4e91-b5cd-77d554b755de" ---
                // Let's make first 30 bots like this target user
                if (i <= 30) 
                {
                    var targetUserId = "e998c393-e16a-4e91-b5cd-77d554b755de";
                    var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
                    
                    // Check if swipe already exists
                    var existingSwipe = await context.Swipes
                        .FirstOrDefaultAsync(s => s.LikerId == user.Id && s.LikeeId == targetUserId);
                        
                    if (existingSwipe == null)
                    {
                        var swipe = new Swipe
                        {
                            LikerId = user.Id,
                            LikeeId = targetUserId,
                            IsLike = true,
                            CreatedAt = DateTime.UtcNow,
                            ExpiresAt = DateTime.UtcNow.AddDays(30)
                        };
                        context.Swipes.Add(swipe);
                        await context.SaveChangesAsync();
                    }
                }
            }

            // --------------------
        }
    }
}

