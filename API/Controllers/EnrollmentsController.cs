using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs.EnrollmentDTOs;
using Application.Interfaces.Services;

namespace API.Controllers;

// ===== ENROLLMENTS CONTROLLER =====
[ApiController]
[Route("api/enrollments")]
[Authorize]
public class EnrollmentsController : ControllerBase
{
    private readonly IEnrollmentService _enrollmentService;
    private readonly ILogger<EnrollmentsController> _logger;

    public EnrollmentsController(IEnrollmentService enrollmentService, ILogger<EnrollmentsController> logger)
    {
        _enrollmentService = enrollmentService;
        _logger = logger;
    }

    // POST /api/enrollments
    [HttpPost]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Enroll([FromBody] CreateEnrollmentDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await _enrollmentService.EnrollAsync(studentId, dto.CourseId);
            return result.IsSuccess
                ? CreatedAtAction(nameof(GetMyEnrollments), result.Value)
                : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in Enroll");
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // DELETE /api/enrollments/{id}
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> CancelEnrollment(Guid id)
    {
        try
        {
            var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await _enrollmentService.CancelEnrollmentAsync(id, studentId);
            return result.IsSuccess ? NoContent() : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in CancelEnrollment {Id}", id);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // PATCH /api/enrollments/{id}/progress
    [HttpPatch("{id:guid}/progress")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> UpdateProgress(Guid id, [FromBody] UpdateProgressDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await _enrollmentService.UpdateProgressAsync(id, dto.ProgressPercent, studentId);
            return result.IsSuccess ? Ok(result.Value) : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in UpdateProgress {Id}", id);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // GET /api/enrollments/my
    [HttpGet("my")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> GetMyEnrollments()
    {
        try
        {
            var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await _enrollmentService.GetMyEnrollmentsAsync(studentId);
            return result.IsSuccess ? Ok(result.Value) : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetMyEnrollments");
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // GET /api/enrollments (Admin only)
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAllEnrollments([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        try
        {
            var result = await _enrollmentService.GetAllEnrollmentsAsync(page, pageSize);
            return result.IsSuccess ? Ok(result.Value) : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetAllEnrollments");
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }
}

