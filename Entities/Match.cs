using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ChatBackend.Entities
{
    [Table("Matches")]
    public class Match
    {
        public int Id { get; set; }

        public string User1Id { get; set; } = null!;
        public string User2Id { get; set; } = null!;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsBlocked { get; set; } = false; // true = blocked by either user

        // Navigation
        [ForeignKey("User1Id")]
        public virtual ApplicationUser User1 { get; set; } = null!;
        
        [ForeignKey("User2Id")]
        public virtual ApplicationUser User2 { get; set; } = null!;
    }
}
