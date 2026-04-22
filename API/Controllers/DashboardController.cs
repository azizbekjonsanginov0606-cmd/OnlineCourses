using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.Common;
using Application.Interfaces.Services;

namespace API.Controllers;

// ===== DASHBOARD CONTROLLER =====
[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = "Admin")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(IDashboardService dashboardService, ILogger<DashboardController> logger)
    {
        _dashboardService = dashboardService;
        _logger = logger;
    }

    // GET /api/dashboard/summary
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary()
    {
        try
        {
            var result = await _dashboardService.GetSummaryAsync();
            return result.IsSuccess ? Ok(result.Value) : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetSummary");
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // GET /api/dashboard/top-courses
    [HttpGet("top-courses")]
    public async Task<IActionResult> GetTopCourses()
    {
        try
        {
            var result = await _dashboardService.GetTopCoursesAsync();
            return result.IsSuccess ? Ok(result.Value) : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetTopCourses");
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // GET /api/dashboard/enrollments-by-month
    [HttpGet("enrollments-by-month")]
    public async Task<IActionResult> GetEnrollmentsByMonth()
    {
        try
        {
            var result = await _dashboardService.GetEnrollmentsByMonthAsync();
            return result.IsSuccess ? Ok(result.Value) : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetEnrollmentsByMonth");
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // GET /api/dashboard/revenue-by-category
    [HttpGet("revenue-by-category")]
    public async Task<IActionResult> GetRevenueByCategory()
    {
        try
        {
            var result = await _dashboardService.GetRevenueByCategoryAsync();
            return result.IsSuccess ? Ok(result.Value) : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetRevenueByCategory");
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // GET /api/dashboard/completion-rate
    [HttpGet("completion-rate")]
    public async Task<IActionResult> GetCompletionRate()
    {
        try
        {
            var result = await _dashboardService.GetCompletionRateAsync();
            return result.IsSuccess ? Ok(result.Value) : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetCompletionRate");
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // GET /api/dashboard/instructor/{instructorId}
    [HttpGet("instructor/{instructorId}")]
    [Authorize(Roles = "Admin,Instructor")]
    public async Task<IActionResult> GetInstructorStats(string instructorId)
    {
        try
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var isAdmin = User.IsInRole(UserRoles.Admin);

            // Инструктор танҳо омори худро метавонад бинад
            if (!isAdmin && currentUserId != instructorId)
                return StatusCode(403, new { error = "Шумо ҳуқуқи дидани омори инструктори дигарро надоред" });

            var result = await _dashboardService.GetInstructorStatsAsync(instructorId);
            return result.IsSuccess ? Ok(result.Value) : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetInstructorStats {InstructorId}", instructorId);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // GET /api/dashboard/students-progress
    [HttpGet("students-progress")]
    public async Task<IActionResult> GetStudentsProgress()
    {
        try
        {
            var result = await _dashboardService.GetStudentsProgressAsync();
            return result.IsSuccess ? Ok(result.Value) : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetStudentsProgress");
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // GET /api/dashboard/ratings-distribution
    [HttpGet("ratings-distribution")]
    public async Task<IActionResult> GetRatingsDistribution()
    {
        try
        {
            var result = await _dashboardService.GetRatingsDistributionAsync();
            return result.IsSuccess ? Ok(result.Value) : StatusCode(result.StatusCode, new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetRatingsDistribution");
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }
}


