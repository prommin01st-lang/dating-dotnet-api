using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace ChatBackend.Entities
{

    public class ApplicationUser : IdentityUser
    {
        [StringLength(100)]
        public string? FirstName { get; set; }

        [StringLength(100)]
        public string? LastName { get; set; }

        /// <summary>
        /// URL ของรูปโปรไฟล์หลัก (สามารถดึงจาก UserPhotos ที่ IsMain=true ได้เช่นกัน)
        /// </summary>
        public string? ProfilePictureUrl { get; set; }

        // --- Dating Profile Info ---
        public DateTime DateOfBirth { get; set; }
        
        [StringLength(20)]
        public string? Gender { get; set; } // "Male", "Female", "Other"
        
        [StringLength(500)]
        public string? Introduction { get; set; } // Bio
        
        [StringLength(100)]
        public string? City { get; set; }
        
        [StringLength(100)]
        public string? Country { get; set; }

        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;
        
        // Soft Delete
        public bool IsDeleted { get; set; } = false;
        
        // Hide Profile from Discovery
        public bool IsProfileHidden { get; set; } = false;

        public string? RefreshToken { get; set; }
        public DateTime? RefreshTokenExpiryTime { get; set; }

        // --- Discovery Preferences ---
        [StringLength(10)]
        public string LookingFor { get; set; } = "all"; // "male", "female", "all"
        public int MinAgePreference { get; set; } = 18;
        public int MaxAgePreference { get; set; } = 99;
        public int MaxDistancePreference { get; set; } = 100; // in KM

        // --- Geolocation ---
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public DateTime? LocationLastUpdated { get; set; }



        // --- Navigation Properties ---

        public virtual ICollection<UserPhoto> Photos { get; set; } = new List<UserPhoto>();
        
        // Swipes ที่เราเป็นคนปัด (Liker)
        public virtual ICollection<Swipe> SwipesSent { get; set; } = new List<Swipe>();
        
        // Swipes ที่คนอื่นปัดเรา (Likee)
        public virtual ICollection<Swipe> SwipesReceived { get; set; } = new List<Swipe>();

        // Matches ที่เราเกี่ยวข้อง
        public virtual ICollection<Match> MatchesAsUser1 { get; set; } = new List<Match>();
        public virtual ICollection<Match> MatchesAsUser2 { get; set; } = new List<Match>();


        // --- Chat System ---
        public virtual ICollection<ConversationParticipant> ConversationParticipants { get; set; } = new List<ConversationParticipant>();
        public virtual ICollection<Message> SentMessages { get; set; } = new List<Message>();
    }
}