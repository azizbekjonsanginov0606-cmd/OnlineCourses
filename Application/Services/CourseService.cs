using Application.Interfaces.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Application.Common;
using Application.DTOs.CourseDTOs;
using Application.Interfaces.Repositories;
using Domain.Entities;
using Domain.Enums;

namespace Application.Services;

public class CourseService : ICourseService
{
    private readonly ICourseRepository _courseRepository;
    private readonly IMemoryCache _memoryCache;
    private readonly IFileService _fileService;
    private readonly ILogger<CourseService> _logger;

    public CourseService(
        ICourseRepository courseRepository,
        IMemoryCache memoryCache,
        IFileService fileService,
        ILogger<CourseService> logger)
    {
        _courseRepository = courseRepository;
        _memoryCache = memoryCache;
        _fileService = fileService;
        _logger = logger;
    }

    public async Task<Result<PagedResult<CourseDto>>> GetCoursesAsync(CourseFilterDto filter)
    {
        try
        {
            filter.PageSize = Math.Clamp(filter.PageSize, 1, 50);
            filter.Page = Math.Max(1, filter.Page);

            var result = await _courseRepository.GetAllAsync(filter);
            _logger.LogInformation("Fetched {Count} courses (Page={Page})", result.Items.Count, filter.Page);
            return Result<PagedResult<CourseDto>>.Success(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching courses");
            return Result<PagedResult<CourseDto>>.Failure("Хатогӣ ҳангоми гирифтани курсҳо");
        }
    }

    public async Task<Result<CourseDto>> GetCourseByIdAsync(Guid id)
    {
        try
        {
            var course = await _courseRepository.GetDtoByIdAsync(id);
            if (course is null)
            {
                _logger.LogWarning("Course {Id} not found", id);
                return Result<CourseDto>.NotFound($"Курс бо ID {id} ёфт нашуд");
            }
            return Result<CourseDto>.Success(course);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching course {Id}", id);
            return Result<CourseDto>.Failure("Хатогӣ ҳангоми гирифтани курс");
        }
    }

    public async Task<Result<CourseDto>> CreateCourseAsync(CreateCourseDto dto, string instructorId)
    {
        try
        {
            var course = new Course
            {
                Id = Guid.NewGuid(),
                Title = dto.Title,
                Description = dto.Description,
                Price = dto.Price,
                Level = dto.Level,
                CategoryId = dto.CategoryId,
                InstructorId = instructorId,
                IsPublished = false,
                CreatedAt = DateTime.UtcNow
            };

            var created = await _courseRepository.CreateAsync(course);
            _logger.LogInformation("Course created: {Id} by Instructor {InstructorId}", created.Id, instructorId);

            // Инвалидация кэши summary
            _memoryCache.Remove("categories_all");

            var resultDto = await _courseRepository.GetDtoByIdAsync(created.Id);
            return Result<CourseDto>.Success(resultDto!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating course by instructor {InstructorId}", instructorId);
            return Result<CourseDto>.Failure("Хатогӣ ҳангоми сохтани курс");
        }
    }

    public async Task<Result<CourseDto>> UpdateCourseAsync(Guid id, UpdateCourseDto dto, string instructorId)
    {
        try
        {
            var course = await _courseRepository.GetByIdAsync(id);
            if (course is null)
                return Result<CourseDto>.NotFound("Курс ёфт нашуд");

            if (course.InstructorId != instructorId)
            {
                _logger.LogWarning("Instructor {InstructorId} tried to update course {CourseId} owned by {OwnerId}",
                    instructorId, id, course.InstructorId);
                return Result<CourseDto>.Forbidden("Шумо ҳуқуқи таҳрир кардани ин курсро надоред");
            }

            if (dto.Title is not null) course.Title = dto.Title;
            if (dto.Description is not null) course.Description = dto.Description;
            if (dto.Price.HasValue) course.Price = dto.Price.Value;
            if (dto.Level.HasValue) course.Level = dto.Level.Value;
            if (dto.CategoryId.HasValue) course.CategoryId = dto.CategoryId.Value;

            await _courseRepository.UpdateAsync(course);
            _logger.LogInformation("Course {Id} updated by instructor {InstructorId}", id, instructorId);

            var resultDto = await _courseRepository.GetDtoByIdAsync(id);
            return Result<CourseDto>.Success(resultDto!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating course {Id}", id);
            return Result<CourseDto>.Failure("Хатогӣ ҳангоми навсозии курс");
        }
    }

    public async Task<Result<bool>> DeleteCourseAsync(Guid id, string userId, bool isAdmin)
    {
        try
        {
            var course = await _courseRepository.GetByIdAsync(id);
            if (course is null)
                return Result<bool>.NotFound("Курс ёфт нашуд");

            if (!isAdmin && course.InstructorId != userId)
            {
                _logger.LogWarning("User {UserId} tried to delete course {CourseId} without permission", userId, id);
                return Result<bool>.Forbidden("Шумо ҳуқуқи нест кардани ин курсро надоред");
            }

            await _courseRepository.DeleteAsync(course);
            _logger.LogInformation("Course {Id} deleted by user {UserId}", id, userId);
            return Result<bool>.Success(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting course {Id}", id);
            return Result<bool>.Failure("Хатогӣ ҳангоми нест кардани курс");
        }
    }

    public async Task<Result<bool>> TogglePublishAsync(Guid id, string instructorId)
    {
        try
        {
            var course = await _courseRepository.GetByIdAsync(id);
            if (course is null)
                return Result<bool>.NotFound("Курс ёфт нашуд");

            if (course.InstructorId != instructorId)
                return Result<bool>.Forbidden("Шумо ҳуқуқи идора кардани ин курсро надоред");

            course.IsPublished = !course.IsPublished;
            await _courseRepository.UpdateAsync(course);

            _logger.LogInformation("Course {Id} publish status toggled to {Status} by instructor {InstructorId}",
                id, course.IsPublished, instructorId);
            return Result<bool>.Success(course.IsPublished);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error toggling publish status for course {Id}", id);
            return Result<bool>.Failure("Хатогӣ ҳангоми иваз кардани вазъи нашр");
        }
    }

    public async Task<Result<string>> UploadThumbnailAsync(Guid id, IFormFile file, string instructorId)
    {
        try
        {
            var course = await _courseRepository.GetByIdAsync(id);
            if (course is null)
                return Result<string>.NotFound("Курс ёфт нашуд");

            if (course.InstructorId != instructorId)
                return Result<string>.Forbidden("Шумо ҳуқуқи иваз кардани расми ин курсро надоред");

            var saveResult = await _fileService.SaveThumbnailAsync(file, id);
            if (!saveResult.IsSuccess)
                return Result<string>.Failure(saveResult.Error!);

            // Нест кардани файли куҳна
            if (!string.IsNullOrEmpty(course.ThumbnailPath))
                _fileService.DeleteFile(course.ThumbnailPath);

            course.ThumbnailPath = saveResult.Value;
            await _courseRepository.UpdateAsync(course);

            _logger.LogInformation("Thumbnail uploaded for course {Id}", id);
            return Result<string>.Success(saveResult.Value!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading thumbnail for course {Id}", id);
            return Result<string>.Failure("Хатогӣ ҳангоми бор кардани расм");
        }
    }

    public async Task<Result<List<CategoryDto>>> GetCategoriesAsync()
    {
        try
        {
            const string key = "categories_all";
            if (_memoryCache.TryGetValue(key, out List<CategoryDto>? cached))
                return Result<List<CategoryDto>>.Success(cached!);

            var categories = await _courseRepository.GetAllAsync(new CourseFilterDto { PageSize = 1000 });
            // Гирифтани категорияҳо аз репозитория (ин метод дар репозитория ҷудо аст)
            // Барои соддагӣ, дар CourseRepository GetCategoriesAsync илова мешавад
            _logger.LogWarning("GetCategoriesAsync called without dedicated category repository method");
            return Result<List<CategoryDto>>.Success(new List<CategoryDto>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching categories");
            return Result<List<CategoryDto>>.Failure("Хатогӣ ҳангоми гирифтани категорияҳо");
        }
    }
}
