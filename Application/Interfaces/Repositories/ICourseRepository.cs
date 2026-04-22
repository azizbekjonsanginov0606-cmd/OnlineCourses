using Application.Common;
using Application.DTOs;
using Application.DTOs.CourseDTOs;
using Application.DTOs.EnrollmentDTOs;
using Domain.Entities;
using Domain.Enums;

namespace Application.Interfaces.Repositories;

public interface ICourseRepository
{
    Task<PagedResult<CourseDto>> GetAllAsync(CourseFilterDto filter);
    Task<Course?> GetByIdAsync(Guid id);
    Task<CourseDto?> GetDtoByIdAsync(Guid id);
    Task<Course> CreateAsync(Course course);
    Task UpdateAsync(Course course);
    Task DeleteAsync(Course course);
    Task<bool> ExistsAsync(Guid id);
    Task<List<TopCourseDto>> GetTopCoursesAsync(int count, string? instructorId = null);
    Task<List<CompletionRateDto>> GetCompletionRatesAsync();
    Task<List<CategoryRevenueDto>> GetRevenueByCategoryAsync();
}
