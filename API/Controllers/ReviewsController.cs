using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.Common;
using Application.DTOs.EnrollmentDTOs;
using Application.Interfaces.Services;

namespace API.Controllers;

// ===== REVIEWS CONTROLLER =====
[ApiController]
[Route("api/courses/{courseId:guid}/reviews")]
public class ReviewsController : ControllerBase
{
    private readonly IReviewService _reviewService;
    private readonly ILogger<ReviewsController> _logger;

    public ReviewsController(IReviewService reviewService, ILogger<ReviewsController> logger)
    {
        _reviewService = reviewService;
        _logger = logger;
    }

    // GET /api/courses/{courseId}/reviews
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetReviews(Guid courseId)
    {
        try
        {
            var result = await _reviewService.GetReviewsAsync(courseId);
            return result.IsSuccess ? Ok(result.Value) : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetReviews for course {CourseId}", courseId);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // POST /api/courses/{courseId}/reviews
    [HttpPost]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> CreateReview(Guid courseId, [FromBody] CreateReviewDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await _reviewService.CreateReviewAsync(courseId, dto, studentId);
            return result.IsSuccess ? CreatedAtAction(nameof(GetReviews), new { courseId }, result.Value)
                : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in CreateReview for course {CourseId}", courseId);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // PUT /api/courses/{courseId}/reviews/{id}
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> UpdateReview(Guid courseId, Guid id, [FromBody] UpdateReviewDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await _reviewService.UpdateReviewAsync(courseId, id, dto, studentId);
            return result.IsSuccess ? Ok(result.Value) : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in UpdateReview {Id}", id);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // DELETE /api/courses/{courseId}/reviews/{id}
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin,Student")]
    public async Task<IActionResult> DeleteReview(Guid courseId, Guid id)
    {
        try
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var isAdmin = User.IsInRole(UserRoles.Admin);
            var result = await _reviewService.DeleteReviewAsync(courseId, id, userId, isAdmin);
            return result.IsSuccess ? NoContent() : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in DeleteReview {Id}", id);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }
}
