using ChatBackend.Services.FileStorage;

namespace ChatBackend.Services.FileStorage
{
    public class LocalFileStorageService : IFileStorageService
    {
        private readonly IWebHostEnvironment _env;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly string _uploadsFolder;

        public LocalFileStorageService(IWebHostEnvironment env, IHttpContextAccessor httpContextAccessor, IConfiguration config)
        {
            _env = env;
            _httpContextAccessor = httpContextAccessor;
            _uploadsFolder = config["FileStorage:LocalPath"] ?? "uploads";
        }

        public async Task<string> UploadFileAsync(IFormFile file, string fileName)
        {
            using var stream = file.OpenReadStream();
            return await UploadFileAsync(stream, fileName, file.ContentType);
        }

        public async Task<string> UploadFileAsync(Stream stream, string fileName, string contentType)
        {
            // 1. Prepare Directory
            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploadsPath = Path.Combine(webRoot, _uploadsFolder);

            if (!Directory.Exists(uploadsPath))
            {
                Directory.CreateDirectory(uploadsPath);
            }

            // 2. Save File
            var filePath = Path.Combine(uploadsPath, fileName);

            // (Fix) Ensure the directory for the specific file exists (e.g. if fileName has subdirectories)
            var fileDirectory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(fileDirectory) && !Directory.Exists(fileDirectory))
            {
                Directory.CreateDirectory(fileDirectory);
            }

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await stream.CopyToAsync(fileStream);
            }

            // 3. Generate URL
            var request = _httpContextAccessor.HttpContext!.Request;
            var baseUrl = $"{request.Scheme}://{request.Host}";
            var fileUrl = $"{baseUrl}/{_uploadsFolder}/{fileName}";

            return fileUrl;
        }

        public Task DeleteFileAsync(string fileName)
        {
            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var filePath = Path.Combine(webRoot, _uploadsFolder, fileName);

            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }

            return Task.CompletedTask;
        }
    }
}
