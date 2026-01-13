using ChatBackend.Data;
using ChatBackend.Entities;
using Microsoft.EntityFrameworkCore;

namespace ChatBackend.Services
{
    public class SwipeService : ISwipeService
    {
        private readonly ApplicationDbContext _context;
        private readonly INotificationService _notificationService;

        public SwipeService(ApplicationDbContext context, INotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        public async Task<Match?> SwipeAsync(string likerId, string likeeId, bool isLike)
        {
            // 1. Prevent self-swipe
            if (likerId == likeeId) throw new ArgumentException("Cannot swipe yourself");

            // 2. Check if already swiped
            var existingSwipe = await _context.Swipes
                .FirstOrDefaultAsync(s => s.LikerId == likerId && s.LikeeId == likeeId);

            if (existingSwipe != null)
            {
                // Update existing swipe (optional capability)
                existingSwipe.IsLike = isLike;
                existingSwipe.CreatedAt = DateTime.UtcNow;
            }
            else
            {
                // Add new swipe
                var swipe = new Swipe
                {
                    LikerId = likerId,
                    LikeeId = likeeId,
                    IsLike = isLike,
                    CreatedAt = DateTime.UtcNow,
                    ExpiresAt = DateTime.UtcNow.AddDays(30) // Auto-expire after 30 days
                };
                _context.Swipes.Add(swipe);
            }

            await _context.SaveChangesAsync();

            // 3. If it's a "LIKE", check for Match
            if (isLike)
            {
                return await CheckMatchAsync(likerId, likeeId);
            }

            return null;
        }

        private async Task<Match?> CheckMatchAsync(string likerId, string likeeId)
        {
            // Check if the other person (Likee) has already Liked the current user (Liker)
            var reverseSwipe = await _context.Swipes
                .FirstOrDefaultAsync(s => s.LikerId == likeeId && s.LikeeId == likerId && s.IsLike);

            if (reverseSwipe != null)
            {
                // It's a match!
                // Check if match already exists
                var existingMatch = await _context.Matches
                    .FirstOrDefaultAsync(m => (m.User1Id == likerId && m.User2Id == likeeId) || 
                                              (m.User1Id == likeeId && m.User2Id == likerId));

                if (existingMatch == null)
                {
                    var match = new Match
                    {
                        User1Id = likerId,
                        User2Id = likeeId,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.Matches.Add(match);
                    await _context.SaveChangesAsync();

                    await _notificationService.CreateNotificationAsync(
                        likerId, 
                        "It's a Match!", 
                        "You have matched with a new user!", 
                        Entities.NotificationType.Match, 
                        match.Id.ToString(), 
                        "Match"
                    );

                    await _notificationService.CreateNotificationAsync(
                        likeeId, 
                        "It's a Match!", 
                        "You have matched with a new user!", 
                        Entities.NotificationType.Match, 
                        match.Id.ToString(), 
                        "Match"
                    );

                    return match;
                }
                return existingMatch;
            }

            return null;
        }
    }
}
