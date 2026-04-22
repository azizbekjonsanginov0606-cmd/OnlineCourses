using Microsoft.Extensions.Logging;
using Application.Common;
using Application.DTOs.LessonDTOs;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;

namespace Application.Services;

public class LessonService : ILessonService
{
    private readonly ILessonRepository _lessonRepository;
    private readonly ICourseRepository _courseRepository;
    private readonly IEnrollmentRepository _enrollmentRepository;
    private readonly ILogger<LessonService> _logger;

    public LessonService(
        ILessonRepository lessonRepository,
        ICourseRepository courseRepository,
        IEnrollmentRepository enrollmentRepository,
        ILogger<LessonService> logger)
    {
        _lessonRepository = lessonRepository;
        _courseRepository = courseRepository;
        _enrollmentRepository = enrollmentRepository;
        _logger = logger;
    }

    public async Task<Result<List<LessonDto>>> GetLessonsAsync(Guid courseId, string userId, bool isAdmin, bool isInstructor)
    {
        try
        {
            var course = await _courseRepository.GetByIdAsync(courseId);
            if (course is null)
                return Result<List<LessonDto>>.NotFound("Курс ёфт нашуд");

            if (!isAdmin)
            {
                // Агар инструктор бошад, танҳо курсҳои худашро бинад
                if (isInstructor && course.InstructorId != userId)
                    return Result<List<LessonDto>>.Forbidden("Дастрасӣ манъ аст");

                // Агар студент бошад, бояд сабт шуда бошад
                if (!isInstructor)
                {
                    var isEnrolled = await _enrollmentRepository.IsStudentEnrolledAsync(userId, courseId);
                    if (!isEnrolled)
                        return Result<List<LessonDto>>.Forbidden("Барои дидани дарсҳо, шумо бояд ба курс сабт шуда бошед");
                }
            }

            var lessons = await _lessonRepository.GetByCourseIdAsync(courseId);
            var dtos = lessons.Select(MapToDto).ToList();
            return Result<List<LessonDto>>.Success(dtos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching lessons for course {CourseId}", courseId);
            return Result<List<LessonDto>>.Failure("Хатогӣ ҳангоми гирифтани дарсҳо");
        }
    }

    public async Task<Result<LessonDto>> GetLessonByIdAsync(Guid courseId, Guid lessonId, string userId, bool isAdmin, bool isInstructor)
    {
        try
        {
            var course = await _courseRepository.GetByIdAsync(courseId);
            if (course is null)
                return Result<LessonDto>.NotFound("Курс ёфт нашуд");

            if (!isAdmin)
            {
                if (isInstructor && course.InstructorId != userId)
                    return Result<LessonDto>.Forbidden("Дастрасӣ манъ аст");

                if (!isInstructor)
                {
                    var isEnrolled = await _enrollmentRepository.IsStudentEnrolledAsync(userId, courseId);
                    if (!isEnrolled)
                        return Result<LessonDto>.Forbidden("Барои дидани дарс, шумо бояд ба курс сабт шуда бошед");
                }
            }

            var lesson = await _lessonRepository.GetByIdAsync(lessonId);
            if (lesson is null || lesson.CourseId != courseId)
                return Result<LessonDto>.NotFound("Дарс ёфт нашуд");

            return Result<LessonDto>.Success(MapToDto(lesson));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching lesson {LessonId}", lessonId);
            return Result<LessonDto>.Failure("Хатогӣ ҳангоми гирифтани дарс");
        }
    }

    public async Task<Result<LessonDto>> CreateLessonAsync(Guid courseId, CreateLessonDto dto, string instructorId)
    {
        try
        {
            var course = await _courseRepository.GetByIdAsync(courseId);
            if (course is null)
                return Result<LessonDto>.NotFound("Курс ёфт нашуд");

            if (course.InstructorId != instructorId)
                return Result<LessonDto>.Forbidden("Шумо ҳуқуқи илова кардани дарс ба ин курсро надоред");

            var lesson = new Lesson
            {
                Id = Guid.NewGuid(),
                Title = dto.Title,
                Content = dto.Content,
                Order = dto.Order,
                DurationMinutes = dto.DurationMinutes,
                CourseId = courseId,
                CreatedAt = DateTime.UtcNow
            };

            var created = await _lessonRepository.CreateAsync(lesson);
            _logger.LogInformation("Lesson {LessonId} created in course {CourseId}", created.Id, courseId);
            return Result<LessonDto>.Success(MapToDto(created));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating lesson in course {CourseId}", courseId);
            return Result<LessonDto>.Failure("Хатогӣ ҳангоми сохтани дарс");
        }
    }

    public async Task<Result<LessonDto>> UpdateLessonAsync(Guid courseId, Guid lessonId, UpdateLessonDto dto, string instructorId)
    {
        try
        {
            var course = await _courseRepository.GetByIdAsync(courseId);
            if (course is null)
                return Result<LessonDto>.NotFound("Курс ёфт нашуд");

            if (course.InstructorId != instructorId)
                return Result<LessonDto>.Forbidden("Шумо ҳуқуқи таҳрири дарси ин курсро надоред");

            var lesson = await _lessonRepository.GetByIdAsync(lessonId);
            if (lesson is null || lesson.CourseId != courseId)
                return Result<LessonDto>.NotFound("Дарс ёфт нашуд");

            if (dto.Title is not null) lesson.Title = dto.Title;
            if (dto.Content is not null) lesson.Content = dto.Content;
            if (dto.Order.HasValue) lesson.Order = dto.Order.Value;
            if (dto.DurationMinutes.HasValue) lesson.DurationMinutes = dto.DurationMinutes.Value;

            await _lessonRepository.UpdateAsync(lesson);
            _logger.LogInformation("Lesson {LessonId} updated by instructor {InstructorId}", lessonId, instructorId);
            return Result<LessonDto>.Success(MapToDto(lesson));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating lesson {LessonId}", lessonId);
            return Result<LessonDto>.Failure("Хатогӣ ҳангоми навсозии дарс");
        }
    }

    public async Task<Result<bool>> DeleteLessonAsync(Guid courseId, Guid lessonId, string userId, bool isAdmin)
    {
        try
        {
            var course = await _courseRepository.GetByIdAsync(courseId);
            if (course is null)
                return Result<bool>.NotFound("Курс ёфт нашуд");

            if (!isAdmin && course.InstructorId != userId)
                return Result<bool>.Forbidden("Шумо ҳуқуқи нест кардани дарси ин курсро надоред");

            var lesson = await _lessonRepository.GetByIdAsync(lessonId);
            if (lesson is null || lesson.CourseId != courseId)
                return Result<bool>.NotFound("Дарс ёфт нашуд");

            await _lessonRepository.DeleteAsync(lesson);
            _logger.LogInformation("Lesson {LessonId} deleted by user {UserId}", lessonId, userId);
            return Result<bool>.Success(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting lesson {LessonId}", lessonId);
            return Result<bool>.Failure("Хатогӣ ҳангоми нест кардани дарс");
        }
    }

    private static LessonDto MapToDto(Lesson l) => new()
    {
        Id = l.Id,
        Title = l.Title,
        Content = l.Content,
        Order = l.Order,
        DurationMinutes = l.DurationMinutes,
        CreatedAt = l.CreatedAt,
        CourseId = l.CourseId
    };
}
