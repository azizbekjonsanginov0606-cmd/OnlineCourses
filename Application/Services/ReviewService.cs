using Microsoft.Extensions.Logging;
using Application.Common;
using Application.DTOs.EnrollmentDTOs;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;

namespace Application.Services;

public class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviewRepository;
    private readonly IEnrollmentRepository _enrollmentRepository;
    private readonly ICourseRepository _courseRepository;
    private readonly ILogger<ReviewService> _logger;

    public ReviewService(
        IReviewRepository reviewRepository,
        IEnrollmentRepository enrollmentRepository,
        ICourseRepository courseRepository,
        ILogger<ReviewService> logger)
    {
        _reviewRepository = reviewRepository;
        _enrollmentRepository = enrollmentRepository;
        _courseRepository = courseRepository;
        _logger = logger;
    }

    public async Task<Result<List<ReviewDto>>> GetReviewsAsync(Guid courseId)
    {
        try
        {
            if (!await _courseRepository.ExistsAsync(courseId))
                return Result<List<ReviewDto>>.NotFound("Курс ёфт нашуд");

            var reviews = await _reviewRepository.GetByCourseIdAsync(courseId);
            return Result<List<ReviewDto>>.Success(reviews);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching reviews for course {CourseId}", courseId);
            return Result<List<ReviewDto>>.Failure("Хатогӣ ҳангоми гирифтани шарҳҳо");
        }
    }

    public async Task<Result<ReviewDto>> CreateReviewAsync(Guid courseId, CreateReviewDto dto, string studentId)
    {
        try
        {
            if (!await _courseRepository.ExistsAsync(courseId))
                return Result<ReviewDto>.NotFound("Курс ёфт нашуд");

            var isEnrolled = await _enrollmentRepository.IsStudentEnrolledAsync(studentId, courseId);
            if (!isEnrolled)
                return Result<ReviewDto>.Failure("Барои гузоштани шарҳ, шумо бояд ба курс сабт шуда бошед");

            var existing = await _reviewRepository.GetByStudentAndCourseAsync(studentId, courseId);
            if (existing is not null)
                return Result<ReviewDto>.Failure("Шумо аллакай барои ин курс шарҳ гузоштаед");

            var review = new Review
            {
                Id = Guid.NewGuid(),
                Rating = dto.Rating,
                Comment = dto.Comment,
                CourseId = courseId,
                StudentId = studentId,
                CreatedAt = DateTime.UtcNow
            };

            var created = await _reviewRepository.CreateAsync(review);
            _logger.LogInformation("Review created by student {StudentId} for course {CourseId}", studentId, courseId);

            return Result<ReviewDto>.Success(new ReviewDto
            {
                Id = created.Id,
                Rating = created.Rating,
                Comment = created.Comment,
                CreatedAt = created.CreatedAt,
                StudentId = studentId,
                CourseId = courseId
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating review for course {CourseId}", courseId);
            return Result<ReviewDto>.Failure("Хатогӣ ҳангоми гузоштани шарҳ");
        }
    }

    public async Task<Result<ReviewDto>> UpdateReviewAsync(Guid courseId, Guid reviewId, UpdateReviewDto dto, string studentId)
    {
        try
        {
            var review = await _reviewRepository.GetByIdAsync(reviewId);
            if (review is null)
                return Result<ReviewDto>.NotFound("Шарҳ ёфт нашуд");

            if (review.CourseId != courseId)
                return Result<ReviewDto>.Failure("Шарҳ ба ин курс тааллуқ надорад");

            if (review.StudentId != studentId)
                return Result<ReviewDto>.Forbidden("Шумо ҳуқуқи таҳрири ин шарҳро надоред");

            if (dto.Rating.HasValue) review.Rating = dto.Rating.Value;
            if (dto.Comment is not null) review.Comment = dto.Comment;

            await _reviewRepository.UpdateAsync(review);
            _logger.LogInformation("Review {ReviewId} updated by student {StudentId}", reviewId, studentId);

            return Result<ReviewDto>.Success(new ReviewDto
            {
                Id = review.Id,
                Rating = review.Rating,
                Comment = review.Comment,
                CreatedAt = review.CreatedAt,
                StudentId = studentId,
                CourseId = courseId
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating review {ReviewId}", reviewId);
            return Result<ReviewDto>.Failure("Хатогӣ ҳангоми навсозии шарҳ");
        }
    }

    public async Task<Result<bool>> DeleteReviewAsync(Guid courseId, Guid reviewId, string userId, bool isAdmin)
    {
        try
        {
            var review = await _reviewRepository.GetByIdAsync(reviewId);
            if (review is null)
                return Result<bool>.NotFound("Шарҳ ёфт нашуд");

            if (!isAdmin && review.StudentId != userId)
                return Result<bool>.Forbidden("Шумо ҳуқуқи нест кардани ин шарҳро надоред");

            await _reviewRepository.DeleteAsync(review);
            _logger.LogInformation("Review {ReviewId} deleted by user {UserId}", reviewId, userId);
            return Result<bool>.Success(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting review {ReviewId}", reviewId);
            return Result<bool>.Failure("Хатогӣ ҳангоми нест кардани шарҳ");
        }
    }
}
