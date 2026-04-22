using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Application.Common;
using Application.DTOs.CourseDTOs;
using Application.Interfaces.Services;

namespace WebApi.Controllers;

[ApiController]
[Route("api/courses")]
public class CoursesController : ControllerBase
{
    private readonly ICourseService _courseService;
    private readonly ILogger<CoursesController> _logger;

    public CoursesController(ICourseService courseService, ILogger<CoursesController> logger)
    {
        _courseService = courseService;
        _logger = logger;
    }

    // GET /api/courses
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetCourses([FromQuery] CourseFilterDto filter)
    {
        try
        {
            var result = await _courseService.GetCoursesAsync(filter);
            return result.IsSuccess ? Ok(result.Value) : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetCourses");
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // GET /api/courses/{id}
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetCourse(Guid id)
    {
        try
        {
            var result = await _courseService.GetCourseByIdAsync(id);
            return result.IsSuccess ? Ok(result.Value) : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetCourse {Id}", id);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // POST /api/courses
    [HttpPost]
    [Authorize(Roles = "Instructor")]
    public async Task<IActionResult> CreateCourse([FromBody] CreateCourseDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await _courseService.CreateCourseAsync(dto, instructorId);
            return result.IsSuccess
                ? CreatedAtAction(nameof(GetCourse), new { id = result.Value!.Id }, result.Value)
                : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in CreateCourse");
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // PUT /api/courses/{id}
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Instructor")]
    public async Task<IActionResult> UpdateCourse(Guid id, [FromBody] UpdateCourseDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await _courseService.UpdateCourseAsync(id, dto, instructorId);
            return result.IsSuccess ? Ok(result.Value) : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in UpdateCourse {Id}", id);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // DELETE /api/courses/{id}
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin,Instructor")]
    public async Task<IActionResult> DeleteCourse(Guid id)
    {
        try
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var isAdmin = User.IsInRole(UserRoles.Admin);
            var result = await _courseService.DeleteCourseAsync(id, userId, isAdmin);
            return result.IsSuccess ? NoContent() : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in DeleteCourse {Id}", id);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // PATCH /api/courses/{id}/publish
    [HttpPatch("{id:guid}/publish")]
    [Authorize(Roles = "Instructor")]
    public async Task<IActionResult> TogglePublish(Guid id)
    {
        try
        {
            var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await _courseService.TogglePublishAsync(id, instructorId);
            return result.IsSuccess
                ? Ok(new { isPublished = result.Value, message = result.Value ? "Курс нашр шуд" : "Курс аз нашр бароварда шуд" })
                : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in TogglePublish {Id}", id);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // POST /api/courses/{id}/thumbnail
    [HttpPost("{id:guid}/thumbnail")]
    [Authorize(Roles = "Instructor")]
    public async Task<IActionResult> UploadThumbnail(Guid id, IFormFile file)
    {
        try
        {
            if (file is null)
                return BadRequest(new { error = "Файл интихоб нашудааст" });

            var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await _courseService.UploadThumbnailAsync(id, file, instructorId);
            return result.IsSuccess
                ? Ok(new { thumbnailUrl = $"/uploads/thumbnails/{Path.GetFileName(result.Value)}" })
                : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in UploadThumbnail {Id}", id);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // GET /api/courses/categories
    [HttpGet("categories")]
    [AllowAnonymous]
    public async Task<IActionResult> GetCategories()
    {
        try
        {
            var result = await _courseService.GetCategoriesAsync();
            return result.IsSuccess ? Ok(result.Value) : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetCategories");
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }
}
