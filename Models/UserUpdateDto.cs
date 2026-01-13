namespace ChatBackend.Models
{
    public class UserUpdateDto
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? PhoneNumber { get; set; }
        public bool? IsProfileHidden { get; set; }
        public string? City { get; set; }
        public string? Country { get; set; }
        public string? Introduction { get; set; } // Bio/คำอธิบายตัวตน

        // Preferences
        public string? LookingFor { get; set; } // "male", "female", "all"
        public int? MinAgePreference { get; set; }
        public int? MaxAgePreference { get; set; }
        public int? MaxDistancePreference { get; set; }
        
        // Location Update
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
    }
}
