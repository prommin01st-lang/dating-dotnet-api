namespace ChatBackend.Models
{
    public class MatchDto
    {
        public int Id { get; set; }
        public string UserId { get; set; } = null!;
        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public string? Gender { get; set; }
        public string? ProfilePictureUrl { get; set; }
        public DateTime MatchedAt { get; set; }
        public bool IsBlocked { get; set; }
        
        // Optional: Last message preview
        public string? LastMessagePreview { get; set; }
        public DateTime? LastMessageTime { get; set; }
    }
}
