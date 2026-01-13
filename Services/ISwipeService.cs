using ChatBackend.Entities;

namespace ChatBackend.Services
{
    public interface ISwipeService
    {
        Task<Match?> SwipeAsync(string likerId, string likeeId, bool isLike);
    }
}
