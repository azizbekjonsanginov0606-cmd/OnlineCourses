using Application.Common;
using Application.DTOs.LessonDTOs;

namespace Application.Interfaces.Services;

public interface ILessonService
{
    Task<Result<List<LessonDto>>> GetLessonsAsync(Guid courseId, string userId, bool isAdmin, bool isInstructor);
    Task<Result<LessonDto>> GetLessonByIdAsync(Guid courseId, Guid lessonId, string userId, bool isAdmin, bool isInstructor);
    Task<Result<LessonDto>> CreateLessonAsync(Guid courseId, CreateLessonDto dto, string instructorId);
    Task<Result<LessonDto>> UpdateLessonAsync(Guid courseId, Guid lessonId, UpdateLessonDto dto, string instructorId);
    Task<Result<bool>> DeleteLessonAsync(Guid courseId, Guid lessonId, string userId, bool isAdmin);
}
