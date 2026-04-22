using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Application.Common;
using Application.DTOs.EnrollmentDTOs;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;

namespace Application.Services;

public class EnrollmentService : IEnrollmentService
{
    private readonly IEnrollmentRepository _enrollmentRepository;
    private readonly ICourseRepository _courseRepository;
    private readonly IDistributedCache _redis;
    private readonly ILogger<EnrollmentService> _logger;

    public EnrollmentService(
        IEnrollmentRepository enrollmentRepository,
        ICourseRepository courseRepository,
        IDistributedCache redis,
        ILogger<EnrollmentService> logger)
    {
        _enrollmentRepository = enrollmentRepository;
        _courseRepository = courseRepository;
        _redis = redis;
        _logger = logger;
    }

    public async Task<Result<EnrollmentDto>> EnrollAsync(string studentId, Guid courseId)
    {
        try
        {
            var course = await _courseRepository.GetByIdAsync(courseId);
            if (course is null)
                return Result<EnrollmentDto>.NotFound("Курс ёфт нашуд");

            if (!course.IsPublished)
                return Result<EnrollmentDto>.Failure("Ин курс ҳоло нашр нашудааст");

            var existing = await _enrollmentRepository.GetByStudentAndCourseAsync(studentId, courseId);
            if (existing is not null)
            {
                _logger.LogWarning("Student {StudentId} tried to enroll again in course {CourseId}", studentId, courseId);
                return Result<EnrollmentDto>.Failure("Шумо аллакай ба ин курс сабт шудаед");
            }

            var enrollment = new Enrollment
            {
                Id = Guid.NewGuid(),
                StudentId = studentId,
                CourseId = courseId,
                Status = EnrollmentStatus.Active,
                ProgressPercent = 0,
                EnrolledAt = DateTime.UtcNow
            };

            var created = await _enrollmentRepository.CreateAsync(enrollment);
            _logger.LogInformation("Student {StudentId} enrolled in course {CourseId}", studentId, courseId);

            // Инвалидация кэши Redis
            await _redis.RemoveAsync("dashboard:summary");
            await _redis.RemoveAsync("dashboard:top_courses");

            var dto = MapToDto(created, course.Title, course.ThumbnailPath, studentId);
            return Result<EnrollmentDto>.Success(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error enrolling student {StudentId} in course {CourseId}", studentId, courseId);
            return Result<EnrollmentDto>.Failure("Хатогӣ ҳангоми сабти ном");
        }
    }

    public async Task<Result<bool>> CancelEnrollmentAsync(Guid enrollmentId, string studentId)
    {
        try
        {
            var enrollment = await _enrollmentRepository.GetByIdAsync(enrollmentId);
            if (enrollment is null)
                return Result<bool>.NotFound("Сабти ном ёфт нашуд");

            if (enrollment.StudentId != studentId)
                return Result<bool>.Forbidden("Шумо ҳуқуқи бекор кардани ин сабтро надоред");

            await _enrollmentRepository.DeleteAsync(enrollment);
            _logger.LogInformation("Enrollment {EnrollmentId} cancelled by student {StudentId}", enrollmentId, studentId);

            await _redis.RemoveAsync("dashboard:summary");
            return Result<bool>.Success(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling enrollment {EnrollmentId}", enrollmentId);
            return Result<bool>.Failure("Хатогӣ ҳангоми бекор кардани сабт");
        }
    }

    public async Task<Result<EnrollmentDto>> UpdateProgressAsync(Guid enrollmentId, int progressPercent, string studentId)
    {
        try
        {
            if (progressPercent < 0 || progressPercent > 100)
                return Result<EnrollmentDto>.Failure("Фоизи пешрафт бояд аз 0 то 100 бошад");

            var enrollment = await _enrollmentRepository.GetByIdAsync(enrollmentId);
            if (enrollment is null)
                return Result<EnrollmentDto>.NotFound("Сабти ном ёфт нашуд");

            if (enrollment.StudentId != studentId)
                return Result<EnrollmentDto>.Forbidden("Шумо ҳуқуқи навсозии ин сабтро надоред");

            enrollment.ProgressPercent = progressPercent;

            if (progressPercent == 100 && enrollment.Status == EnrollmentStatus.Active)
            {
                enrollment.Status = EnrollmentStatus.Completed;
                enrollment.CompletedAt = DateTime.UtcNow;
                _logger.LogInformation("Student {StudentId} completed course {CourseId}", studentId, enrollment.CourseId);
            }

            await _enrollmentRepository.UpdateAsync(enrollment);

            var dto = MapToDto(enrollment,
                enrollment.Course?.Title ?? "",
                enrollment.Course?.ThumbnailPath,
                studentId);
            return Result<EnrollmentDto>.Success(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating progress for enrollment {EnrollmentId}", enrollmentId);
            return Result<EnrollmentDto>.Failure("Хатогӣ ҳангоми навсозии пешрафт");
        }
    }

    public async Task<Result<List<EnrollmentDto>>> GetMyEnrollmentsAsync(string studentId)
    {
        try
        {
            var enrollments = await _enrollmentRepository.GetByStudentAsync(studentId);
            return Result<List<EnrollmentDto>>.Success(enrollments);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching enrollments for student {StudentId}", studentId);
            return Result<List<EnrollmentDto>>.Failure("Хатогӣ ҳангоми гирифтани сабтҳо");
        }
    }

    public async Task<Result<PagedResult<EnrollmentDto>>> GetAllEnrollmentsAsync(int page, int pageSize)
    {
        try
        {
            pageSize = Math.Clamp(pageSize, 1, 50);
            page = Math.Max(1, page);

            var result = await _enrollmentRepository.GetAllAsync(page, pageSize);
            return Result<PagedResult<EnrollmentDto>>.Success(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching all enrollments");
            return Result<PagedResult<EnrollmentDto>>.Failure("Хатогӣ ҳангоми гирифтани ҳамаи сабтҳо");
        }
    }

    private static EnrollmentDto MapToDto(Enrollment e, string courseTitle, string? thumbnailPath, string studentId)
    {
        return new EnrollmentDto
        {
            Id = e.Id,
            EnrolledAt = e.EnrolledAt,
            CompletedAt = e.CompletedAt,
            Status = e.Status,
            ProgressPercent = e.ProgressPercent,
            CourseId = e.CourseId,
            CourseTitle = courseTitle,
            CourseThumbnailUrl = thumbnailPath is not null ? $"/uploads/thumbnails/{Path.GetFileName(thumbnailPath)}" : null,
            StudentId = studentId,
            StudentName = e.Student?.FullName ?? ""
        };
    }
}
