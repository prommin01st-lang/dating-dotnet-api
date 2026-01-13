using ChatBackend.Models;

namespace ChatBackend.Services
{
    public interface IMatchService
    {
        Task<IEnumerable<MatchDto>> GetMatchesAsync(string currentUserId);
        Task<bool> UnmatchAsync(int matchId, string currentUserId);
        Task<bool> BlockUserAsync(int matchId, string currentUserId);
    }
}
