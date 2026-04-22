using Microsoft.AspNetCore.Http;
using Application.Common;

namespace Application.Interfaces.Services;

public interface IFileService
{
    Task<Result<string>> SaveThumbnailAsync(IFormFile file, Guid courseId);
    void DeleteFile(string filePath);
}
