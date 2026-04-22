using Microsoft.AspNetCore.Http;
using Application.Common;
using Application.DTOs;
using Application.DTOs.CourseDTOs;
using Application.DTOs.EnrollmentDTOs;
using Application.DTOs.LessonDTOs;

namespace Application.Interfaces.Services;

public interface ICourseService
{
    Task<Result<PagedResult<CourseDto>>> GetCoursesAsync(CourseFilterDto filter);
    Task<Result<CourseDto>> GetCourseByIdAsync(Guid id);
    Task<Result<CourseDto>> CreateCourseAsync(CreateCourseDto dto, string instructorId);
    Task<Result<CourseDto>> UpdateCourseAsync(Guid id, UpdateCourseDto dto, string instructorId);
    Task<Result<bool>> DeleteCourseAsync(Guid id, string userId, bool isAdmin);
    Task<Result<bool>> TogglePublishAsync(Guid id, string instructorId);
    Task<Result<string>> UploadThumbnailAsync(Guid id, IFormFile file, string instructorId);
    Task<Result<List<CategoryDto>>> GetCategoriesAsync();
}






