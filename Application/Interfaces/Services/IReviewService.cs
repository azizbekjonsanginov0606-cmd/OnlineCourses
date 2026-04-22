using Application.Common;
using Application.DTOs.EnrollmentDTOs;

namespace Application.Interfaces.Services;

public interface IReviewService
{
    Task<Result<List<ReviewDto>>> GetReviewsAsync(Guid courseId);
    Task<Result<ReviewDto>> CreateReviewAsync(Guid courseId, CreateReviewDto dto, string studentId);
    Task<Result<ReviewDto>> UpdateReviewAsync(Guid courseId, Guid reviewId, UpdateReviewDto dto, string studentId);
    Task<Result<bool>> DeleteReviewAsync(Guid courseId, Guid reviewId, string userId, bool isAdmin);
}