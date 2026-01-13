using ChatBackend.Data;
using ChatBackend.Entities;
using ChatBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace ChatBackend.Services
{
    public class MatchService : IMatchService
    {
        private readonly ApplicationDbContext _context;

        public MatchService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<MatchDto>> GetMatchesAsync(string currentUserId)
        {
            // 1. Get all matches
            var matches = await _context.Matches
                .Where(m => !m.IsBlocked && (m.User1Id == currentUserId || m.User2Id == currentUserId))
                .Include(m => m.User1)
                .Include(m => m.User2)
                .ToListAsync();

            // 2. Get user IDs that already have a OneToOne conversation with active messages
            var activeConversationUserIds = await _context.Conversations
                .Where(c => c.Type == ConversationType.OneToOne 
                    && c.Participants.Any(p => p.ApplicationUserId == currentUserId))
                .SelectMany(c => c.Participants)
                .Where(p => p.ApplicationUserId != currentUserId)
                .Select(p => p.ApplicationUserId)
                .ToListAsync();

            // 3. Filter out matches that already have a conversation
            var activeUserIdSet = new HashSet<string>(activeConversationUserIds);

            var matchDtos = matches
                .Where(m => 
                {
                    var otherUserId = m.User1Id == currentUserId ? m.User2Id : m.User1Id;
                    return !activeUserIdSet.Contains(otherUserId);
                })
                .Select(m =>
            {
                // Get the OTHER user (not current user)
                var otherUser = m.User1Id == currentUserId ? m.User2 : m.User1;

                return new MatchDto
                {
                    Id = m.Id,
                    UserId = otherUser.Id,
                    FirstName = otherUser.FirstName ?? "Unknown",
                    LastName = otherUser.LastName ?? "User",
                    Gender = otherUser.Gender,
                    ProfilePictureUrl = otherUser.ProfilePictureUrl,
                    MatchedAt = m.CreatedAt,
                    IsBlocked = m.IsBlocked
                };
            }).OrderByDescending(m => m.MatchedAt);

            return matchDtos;
        }

        public async Task<bool> UnmatchAsync(int matchId, string currentUserId)
        {
            var match = await _context.Matches
                .FirstOrDefaultAsync(m => m.Id == matchId && 
                    (m.User1Id == currentUserId || m.User2Id == currentUserId));

            if (match == null) return false;

            // Delete the match
            _context.Matches.Remove(match);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> BlockUserAsync(int matchId, string currentUserId)
        {
            var match = await _context.Matches
                .FirstOrDefaultAsync(m => m.Id == matchId && 
                    (m.User1Id == currentUserId || m.User2Id == currentUserId));

            if (match == null) return false;

            // Mark as blocked
            match.IsBlocked = true;
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
