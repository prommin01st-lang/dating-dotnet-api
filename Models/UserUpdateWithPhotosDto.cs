using Microsoft.AspNetCore.Http;
using System.Collections.Generic;

namespace ChatBackend.Models
{
    public class UserUpdateWithPhotosDto : UserUpdateDto
    {
        public List<IFormFile>? Photos { get; set; }
        
        /// <summary>
        /// JSON String of Map: PhotoId -> Index
        /// Example: {"10": 0, "12": 1}
        /// </summary>
        public string? PhotoOrderJson { get; set; }
    }
}
