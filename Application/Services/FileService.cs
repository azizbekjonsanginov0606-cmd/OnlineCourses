using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Application.Common;
using Application.Interfaces.Services;

namespace Application.Services;

public class FileService : IFileService
{
    private readonly IConfiguration _config;
    private readonly ILogger<FileService> _logger;

    private static readonly string[] AllowedContentTypes = { "image/jpeg", "image/png" };
    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    public FileService(IConfiguration config, ILogger<FileService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task<Result<string>> SaveThumbnailAsync(IFormFile file, Guid courseId)
    {
        try
        {
            if (file is null || file.Length == 0)
                return Result<string>.Failure("Файл холӣ аст");

            if (!AllowedContentTypes.Contains(file.ContentType.ToLower()))
                return Result<string>.Failure("Танҳо файлҳои JPEG ва PNG иҷозат дода мешаванд");

            var maxSize = _config.GetValue<long>("FileStorage:MaxFileSizeBytes", MaxFileSizeBytes);
            if (file.Length > maxSize)
                return Result<string>.Failure($"Ҳаҷми файл бояд камтар аз {maxSize / 1024 / 1024} MB бошад");

            var uploadPath = _config["FileStorage:UploadPath"] ?? "wwwroot/uploads";
            var thumbnailPath = Path.Combine(uploadPath, "thumbnails");

            if (!Directory.Exists(thumbnailPath))
                Directory.CreateDirectory(thumbnailPath);

            var ext = Path.GetExtension(file.FileName).ToLower();
            var fileName = $"{courseId}_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}{ext}";
            var fullPath = Path.Combine(thumbnailPath, fileName);

            await using var stream = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(stream);

            _logger.LogInformation("Thumbnail saved: {FileName} for course {CourseId}", fileName, courseId);
            return Result<string>.Success(fullPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving thumbnail for course {CourseId}", courseId);
            return Result<string>.Failure("Хатогӣ ҳангоми захира кардани расм");
        }
    }

    public void DeleteFile(string filePath)
    {
        try
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
                _logger.LogInformation("File deleted: {FilePath}", filePath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting file {FilePath}", filePath);
        }
    }
}
