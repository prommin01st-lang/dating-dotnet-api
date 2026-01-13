using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ChatBackend.Entities
{
    [Table("Swipes")]
    public class Swipe
    {
        // PK uses Composite Key defined in DbContext
        
        public string LikerId { get; set; } = null!; // ผู้ปัด
        public string LikeeId { get; set; } = null!; // ผู้ถูกปัด

        public bool IsLike { get; set; } // true = Like, false = Pass (Nope)

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ExpiresAt { get; set; } // Auto-expire after 30 days

        // Navigation
        [ForeignKey("LikerId")]
        public virtual ApplicationUser Liker { get; set; } = null!;

        [ForeignKey("LikeeId")]
        public virtual ApplicationUser Likee { get; set; } = null!;
    }
}
