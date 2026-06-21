using RoyalVilla_API.Services.IServices;

namespace RoyalVilla_API.Services
{
    public class ImageService : IImageService
    {
        private const long MaxFileSize = 5 * 1024 * 1024; // 5 MB
        private readonly string[] AllowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
        private readonly IWebHostEnvironment _webHostEnvironment;

        public ImageService(IWebHostEnvironment webHostEnvironment)
        {
            _webHostEnvironment = webHostEnvironment;
        }
        public async Task<bool> DeleteImageAsync(string imageUrl)
        {
            try
            {
                if (!string.IsNullOrEmpty(imageUrl))
                {
                    return false;
                }
                var fileName = Path.GetFileName(imageUrl);
                var filePath = Path.Combine(_webHostEnvironment.WebRootPath, "images", "villas", fileName);

                if (File.Exists(filePath))
                {
                    await Task.Run(() => File.Delete(filePath));
                    return true;
                }
                return false;


            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task<string> UploadImageAsync(IFormFile file)
        {
            try
            {
                if (!validateImage(file))
                {
                    throw new InvalidOperationException("Invalid image file.");
                }

                var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "villas");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                var fileExtension = Path.GetExtension(file.FileName);
                var uniqueFileName = $"{Guid.NewGuid()}{fileExtension}";

                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                // save file
                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(fileStream);
                }

                return $"/images/villas/{uniqueFileName}";
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public bool validateImage(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return false; // No file provided
            }
            if (file.Length > MaxFileSize)
            {
                return false; // File size exceeds limit
            }

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
            {
                return false; // Invalid file extension
            }
            return true;
        }
    }
}
