using Microsoft.EntityFrameworkCore;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;

namespace Infrastructure.Services;

/// <summary>
/// Dashboard summary builder — прямой доступ к DbContext для агрегатных запросов
/// </summary>
public class DashboardSummaryBuilder
{
    private readonly AppDbContext _db;

    public DashboardSummaryBuilder(AppDbContext db) => _db = db;

    public async Task<Application.DTOs.DashboardSummaryDto> BuildAsync()
    {
        var totalCourses = await _db.Courses.CountAsync();
        var publishedCourses = await _db.Courses.CountAsync(c => c.IsPublished);
        var totalEnrollments = await _db.Enrollments.CountAsync();
        var activeEnrollments = await _db.Enrollments.CountAsync(e => e.Status == EnrollmentStatus.Active);
        var completedEnrollments = await _db.Enrollments.CountAsync(e => e.Status == EnrollmentStatus.Completed);
        var totalReviews = await _db.Reviews.CountAsync();

        var avgRating = totalReviews > 0
            ? await _db.Reviews.AverageAsync(r => (double)r.Rating)
            : 0;

        var totalRevenue = await _db.Enrollments
            .Include(e => e.Course)
            .SumAsync(e => e.Course.Price);

        // Шумораи студентҳо аз IdentityUserRole
        var studentRoleId = await _db.Roles
            .Where(r => r.Name == "Student")
            .Select(r => r.Id)
            .FirstOrDefaultAsync();

        var totalStudents = studentRoleId != null
            ? await _db.UserRoles.CountAsync(ur => ur.RoleId == studentRoleId)
            : 0;

        var instructorRoleId = await _db.Roles
            .Where(r => r.Name == "Instructor")
            .Select(r => r.Id)
            .FirstOrDefaultAsync();

        var totalInstructors = instructorRoleId != null
            ? await _db.UserRoles.CountAsync(ur => ur.RoleId == instructorRoleId)
            : 0;

        return new Application.DTOs.DashboardSummaryDto
        {
            TotalCourses = totalCourses,
            PublishedCourses = publishedCourses,
            TotalStudents = totalStudents,
            TotalInstructors = totalInstructors,
            TotalEnrollments = totalEnrollments,
            ActiveEnrollments = activeEnrollments,
            CompletedEnrollments = completedEnrollments,
            TotalRevenue = totalRevenue,
            AveragePlatformRating = Math.Round(avgRating, 2),
            TotalReviews = totalReviews
        };
    }
}
