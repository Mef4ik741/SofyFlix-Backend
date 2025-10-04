using System.Net;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Configuration;

namespace Cloudinary;

public class CloudinaryService : ICloudinaryService
{
    private readonly CloudinaryDotNet.Cloudinary _cloudinary;

        public CloudinaryService(IConfiguration configuration)
        {
            var cloudName = configuration["Cloudinary:CloudName"];
            var apiKey = configuration["Cloudinary:ApiKey"];
            var apiSecret = configuration["Cloudinary:ApiSecret"];

            _cloudinary = new CloudinaryDotNet.Cloudinary(new Account(cloudName, apiKey, apiSecret));
        }

        // 🔹 Метод для фото
        public async Task<string?> UploadAsync(Stream fileStream, string fileName)
        {
            if (fileStream == null || fileStream.Length == 0)
            {
                Console.WriteLine("Ошибка: Пустой поток файла");
                return null;
            }

            fileStream.Position = 0;

            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(fileName, fileStream),
                UseFilename = true,
                UniqueFilename = true,
                Overwrite = false
            };

            var uploadResult = await _cloudinary.UploadAsync(uploadParams);

            if (uploadResult.Error != null)
            {
                Console.WriteLine($"Ошибка загрузки: {uploadResult.Error.Message}");
                return null;
            }

            if (uploadResult.StatusCode != HttpStatusCode.OK)
            {
                Console.WriteLine($"Cloudinary вернул статус: {uploadResult.StatusCode}");
                return null;
            }

            return uploadResult.SecureUrl?.ToString();
        }

        public async Task<string?> UploadVoiceAsync(Stream fileStream, string fileName)
        {
            if (fileStream == null || fileStream.Length == 0)
            {
                Console.WriteLine("Ошибка: Пустой поток файла");
                return null;
            }

            fileStream.Position = 0;

            var ext = Path.GetExtension(fileName)?.ToLowerInvariant() ?? string.Empty;
            var audioExts = new HashSet<string> { ".mp3", ".wav", ".ogg", ".m4a", ".aac", ".flac", ".weba", ".opus" };
            var videoExts = new HashSet<string> { ".mp4", ".mov", ".webm", ".mkv", ".avi" };

            UploadResult? uploadResult;

            if (videoExts.Contains(ext))
            {
                var uploadParams = new VideoUploadParams
                {
                    File = new FileDescription(fileName, fileStream),
                    UseFilename = true,
                    UniqueFilename = true,
                    Overwrite = false
                };
                uploadResult = await _cloudinary.UploadAsync(uploadParams);
            }
            else if (audioExts.Contains(ext))
            {
                var uploadParams = new RawUploadParams
                {
                    File = new FileDescription(fileName, fileStream),
                    UseFilename = true,
                    UniqueFilename = true,
                    Overwrite = false
                };
                uploadResult = await _cloudinary.UploadAsync(uploadParams);
            }
            else
            {
                // Fallback: авто-определение типа через raw params
                var uploadParams = new RawUploadParams
                {
                    File = new FileDescription(fileName, fileStream),
                    UseFilename = true,
                    UniqueFilename = true,
                    Overwrite = false
                };
                uploadResult = await _cloudinary.UploadAsync(uploadParams);
            }

            if (uploadResult == null)
            {
                Console.WriteLine("Ошибка: uploadResult null");
                return null;
            }

            if (uploadResult.Error != null)
            {
                Console.WriteLine($"Ошибка загрузки: {uploadResult.Error.Message}");
                return null;
            }

            if (uploadResult.StatusCode != HttpStatusCode.OK)
            {
                Console.WriteLine($"Cloudinary вернул статус: {uploadResult.StatusCode}");
                return null;
            }

            return uploadResult.SecureUrl?.ToString();
        }
        
        public async Task<bool> DeleteAsync(string publicId)
        {
            if (string.IsNullOrWhiteSpace(publicId))
            {
                Console.WriteLine("Ошибка: publicId пустой");
                return false;
            }

            var deletionParams = new DeletionParams(publicId);
            var result = await _cloudinary.DestroyAsync(deletionParams);

            if (result.Error != null)
            {
                Console.WriteLine($"Ошибка удаления: {result.Error.Message}");
                return false;
            }

            return result.Result == "ok";
        }
    }
