using Application.Common;
using Application.DTOs;
using Application.DTOs.EnrollmentDTOs;
using Domain.Entities;

namespace Application.Interfaces.Repositories;


public interface IEnrollmentRepository
{
    Task<Enrollment?> GetByIdAsync(Guid id);
    Task<Enrollment?> GetByStudentAndCourseAsync(string studentId, Guid courseId);
    Task<PagedResult<EnrollmentDto>> GetAllAsync(int page, int pageSize);
    Task<List<EnrollmentDto>> GetByStudentAsync(string studentId);
    Task<Enrollment> CreateAsync(Enrollment enrollment);
    Task UpdateAsync(Enrollment enrollment);
    Task DeleteAsync(Enrollment enrollment);
    Task<bool> IsStudentEnrolledAsync(string studentId, Guid courseId);
    Task<List<MonthlyEnrollmentDto>> GetMonthlyEnrollmentsAsync(int months);
    Task<StudentsProgressSummaryDto> GetStudentsProgressSummaryAsync();
}
