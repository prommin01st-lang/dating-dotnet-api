// Namespace ได้ถูกเปลี่ยนเป็น .Models
namespace ChatBackend.Models
{
    // DTO สำหรับส่งข้อมูล User ที่ "ปลอดภัย" กลับไปให้ Client
    // (เราจะไม่ส่ง Password Hash หรือข้อมูล sensitive อื่นๆ)
    public class UserDto
    {
        public required string Id { get; set; }
        public string Email { get; set; } = null!;
        public string? PhoneNumber { get; set; }
        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public string? ProfilePictureUrl { get; set; }
        public bool IsProfileHidden { get; set; }
        public required IList<string> Roles { get; set; }

        // Phase 2: Dating Profile
        public string? Gender { get; set; }
        public int Age { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string? Introduction { get; set; } // Added Introduction
        public ICollection<UserPhotoDto> Photos { get; set; } = new List<UserPhotoDto>();
    }

    public class UserPhotoDto
    {
        public int Id { get; set; }
        public string Url { get; set; } = null!;
        public bool IsMain { get; set; }
        public int OrderIndex { get; set; }
    }
}