namespace ChatBackend.Services.FileStorage
{
    public interface IFileStorageService
    {
        /// <summary>
        /// อัปโหลดไฟล์และคืนค่า URL ของไฟล์
        /// </summary>
        /// <summary>
        /// อัปโหลดไฟล์และคืนค่า URL ของไฟล์
        /// </summary>
        Task<string> UploadFileAsync(IFormFile file, string fileName);

        /// <summary>
        /// อัปโหลดไฟล์จาก Stream (สำหรับไฟล์ที่ถูก Process แล้ว)
        /// </summary>
        Task<string> UploadFileAsync(Stream stream, string fileName, string contentType);

        /// <summary>
        /// ลบไฟล์ (ถ้าจำเป็น)
        /// </summary>
        Task DeleteFileAsync(string fileName);
    }
}
