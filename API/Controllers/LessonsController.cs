using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Application.Common;
using Application.DTOs.EnrollmentDTOs;
using Application.DTOs.LessonDTOs;
using Application.Interfaces.Services;

namespace WebApi.Controllers;

// ===== LESSONS CONTROLLER =====
[ApiController]
[Route("api/courses/{courseId:guid}/lessons")]
[Authorize]
public class LessonsController : ControllerBase
{
    private readonly ILessonService _lessonService;
    private readonly ILogger<LessonsController> _logger;

    public LessonsController(ILessonService lessonService, ILogger<LessonsController> logger)
    {
        _lessonService = lessonService;
        _logger = logger;
    }

    // GET /api/courses/{courseId}/lessons
    [HttpGet]
    public async Task<IActionResult> GetLessons(Guid courseId)
    {
        try
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var isAdmin = User.IsInRole(UserRoles.Admin);
            var isInstructor = User.IsInRole(UserRoles.Instructor);

            var result = await _lessonService.GetLessonsAsync(courseId, userId, isAdmin, isInstructor);
            return result.IsSuccess ? Ok(result.Value) : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetLessons for course {CourseId}", courseId);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // GET /api/courses/{courseId}/lessons/{id}
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetLesson(Guid courseId, Guid id)
    {
        try
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var isAdmin = User.IsInRole(UserRoles.Admin);
            var isInstructor = User.IsInRole(UserRoles.Instructor);

            var result = await _lessonService.GetLessonByIdAsync(courseId, id, userId, isAdmin, isInstructor);
            return result.IsSuccess ? Ok(result.Value) : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetLesson {LessonId}", id);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // POST /api/courses/{courseId}/lessons
    [HttpPost]
    [Authorize(Roles = "Instructor")]
    public async Task<IActionResult> CreateLesson(Guid courseId, [FromBody] CreateLessonDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await _lessonService.CreateLessonAsync(courseId, dto, instructorId);
            return result.IsSuccess
                ? CreatedAtAction(nameof(GetLesson), new { courseId, id = result.Value!.Id }, result.Value)
                : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in CreateLesson for course {CourseId}", courseId);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // PUT /api/courses/{courseId}/lessons/{id}
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Instructor")]
    public async Task<IActionResult> UpdateLesson(Guid courseId, Guid id, [FromBody] UpdateLessonDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await _lessonService.UpdateLessonAsync(courseId, id, dto, instructorId);
            return result.IsSuccess ? Ok(result.Value) : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in UpdateLesson {LessonId}", id);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // DELETE /api/courses/{courseId}/lessons/{id}
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin,Instructor")]
    public async Task<IActionResult> DeleteLesson(Guid courseId, Guid id)
    {
        try
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var isAdmin = User.IsInRole(UserRoles.Admin);
            var result = await _lessonService.DeleteLessonAsync(courseId, id, userId, isAdmin);
            return result.IsSuccess ? NoContent() : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in DeleteLesson {LessonId}", id);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }
}


