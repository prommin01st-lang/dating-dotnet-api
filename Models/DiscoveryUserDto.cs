namespace ChatBackend.Models
{
    public class DiscoveryUserDto
    {
        public string Id { get; set; } = null!;
        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public int Age { get; set; }
        public string? Gender { get; set; }
        public string? Introduction { get; set; }
        public string? City { get; set; }
        public string? Country { get; set; }
        public List<UserPhotoDto> Photos { get; set; } = new List<UserPhotoDto>();
        public int? DistanceKm { get; set; }
    }
}
