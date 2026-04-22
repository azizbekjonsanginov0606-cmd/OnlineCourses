using Application.Common;
using Application.DTOs.EnrollmentDTOs;

namespace Application.Interfaces.Services;

public interface IEnrollmentService
{
    Task<Result<EnrollmentDto>> EnrollAsync(string studentId, Guid courseId);
    Task<Result<bool>> CancelEnrollmentAsync(Guid enrollmentId, string studentId);
    Task<Result<EnrollmentDto>> UpdateProgressAsync(Guid enrollmentId, int progressPercent, string studentId);
    Task<Result<List<EnrollmentDto>>> GetMyEnrollmentsAsync(string studentId);
    Task<Result<PagedResult<EnrollmentDto>>> GetAllEnrollmentsAsync(int page, int pageSize);
}