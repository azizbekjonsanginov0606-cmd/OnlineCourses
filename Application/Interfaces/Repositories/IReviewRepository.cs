using Application.DTOs;
using Application.DTOs.EnrollmentDTOs;
using Domain.Entities;

namespace Application.Interfaces.Repositories;


public interface IReviewRepository
{
    Task<List<ReviewDto>> GetByCourseIdAsync(Guid courseId);
    Task<Review?> GetByIdAsync(Guid id);
    Task<Review?> GetByStudentAndCourseAsync(string studentId, Guid courseId);
    Task<Review> CreateAsync(Review review);
    Task UpdateAsync(Review review);
    Task DeleteAsync(Review review);
    Task<RatingsDistributionDto> GetRatingsDistributionAsync();
}
