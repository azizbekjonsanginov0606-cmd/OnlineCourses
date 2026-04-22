using Microsoft.EntityFrameworkCore;
using Application.Common;
using Application.DTOs;
using Application.DTOs.CourseDTOs;
using Application.DTOs.EnrollmentDTOs;
using Application.Interfaces.Repositories;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;

namespace Infrastructure.Repositories;

// ===== COURSE REPOSITORY =====
public class CourseRepository : ICourseRepository
{
    private readonly AppDbContext _db;

    public CourseRepository(AppDbContext db) => _db = db;

    public async Task<PagedResult<CourseDto>> GetAllAsync(CourseFilterDto filter)
    {
        var query = _db.Courses
            .Include(c => c.Category)
            .Include(c => c.Instructor)
            .Include(c => c.Enrollments)
            .Include(c => c.Reviews)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(c => c.Title.Contains(filter.Search) || c.Description.Contains(filter.Search));

        if (filter.CategoryId.HasValue)
            query = query.Where(c => c.CategoryId == filter.CategoryId.Value);

        if (filter.Level.HasValue)
            query = query.Where(c => c.Level == filter.Level.Value);

        if (filter.MinPrice.HasValue)
            query = query.Where(c => c.Price >= filter.MinPrice.Value);

        if (filter.MaxPrice.HasValue)
            query = query.Where(c => c.Price <= filter.MaxPrice.Value);

        if (filter.IsPublished.HasValue)
            query = query.Where(c => c.IsPublished == filter.IsPublished.Value);

        query = filter.SortBy?.ToLower() switch
        {
            "price" => filter.SortDescending ? query.OrderByDescending(c => c.Price) : query.OrderBy(c => c.Price),
            "rating" => filter.SortDescending
                ? query.OrderByDescending(c => c.Reviews.Any() ? c.Reviews.Average(r => r.Rating) : 0)
                : query.OrderBy(c => c.Reviews.Any() ? c.Reviews.Average(r => r.Rating) : 0),
            "createdat" => filter.SortDescending ? query.OrderByDescending(c => c.CreatedAt) : query.OrderBy(c => c.CreatedAt),
            _ => query.OrderByDescending(c => c.CreatedAt)
        };

        var total = await query.CountAsync();
        var items = await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(c => new CourseDto
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description,
                ThumbnailUrl = c.ThumbnailPath != null ? $"/uploads/thumbnails/{System.IO.Path.GetFileName(c.ThumbnailPath)}" : null,
                Price = c.Price,
                Level = c.Level,
                IsPublished = c.IsPublished,
                CreatedAt = c.CreatedAt,
                CategoryId = c.CategoryId,
                CategoryName = c.Category.Name,
                InstructorId = c.InstructorId,
                InstructorName = c.Instructor.FullName,
                LessonCount = c.Lessons.Count,
                EnrollmentCount = c.Enrollments.Count,
                AverageRating = c.Reviews.Any() ? c.Reviews.Average(r => r.Rating) : 0
            })
            .ToListAsync();

        return PagedResult<CourseDto>.Create(items, total, filter.Page, filter.PageSize);
    }

    public async Task<Course?> GetByIdAsync(Guid id) =>
        await _db.Courses.Include(c => c.Lessons).Include(c => c.Enrollments).FirstOrDefaultAsync(c => c.Id == id);

    public async Task<CourseDto?> GetDtoByIdAsync(Guid id) =>
        await _db.Courses
            .Include(c => c.Category)
            .Include(c => c.Instructor)
            .Include(c => c.Enrollments)
            .Include(c => c.Reviews)
            .Where(c => c.Id == id)
            .Select(c => new CourseDto
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description,
                ThumbnailUrl = c.ThumbnailPath != null ? $"/uploads/thumbnails/{System.IO.Path.GetFileName(c.ThumbnailPath)}" : null,
                Price = c.Price,
                Level = c.Level,
                IsPublished = c.IsPublished,
                CreatedAt = c.CreatedAt,
                CategoryId = c.CategoryId,
                CategoryName = c.Category.Name,
                InstructorId = c.InstructorId,
                InstructorName = c.Instructor.FullName,
                LessonCount = c.Lessons.Count,
                EnrollmentCount = c.Enrollments.Count,
                AverageRating = c.Reviews.Any() ? c.Reviews.Average(r => r.Rating) : 0
            })
            .FirstOrDefaultAsync();

    public async Task<Course> CreateAsync(Course course)
    {
        _db.Courses.Add(course);
        await _db.SaveChangesAsync();
        return course;
    }

    public async Task UpdateAsync(Course course)
    {
        _db.Courses.Update(course);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Course course)
    {
        _db.Courses.Remove(course);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> ExistsAsync(Guid id) => await _db.Courses.AnyAsync(c => c.Id == id);

    public async Task<List<TopCourseDto>> GetTopCoursesAsync(int count, string? instructorId = null)
    {
        var query = _db.Courses
            .Include(c => c.Enrollments)
            .Include(c => c.Reviews)
            .Include(c => c.Instructor)
            .AsQueryable();

        if (instructorId is not null)
            query = query.Where(c => c.InstructorId == instructorId);

        return await query
            .Select(c => new TopCourseDto
            {
                CourseId = c.Id,
                Title = c.Title,
                InstructorName = c.Instructor.FullName,
                EnrollmentCount = c.Enrollments.Count,
                CompletedCount = c.Enrollments.Count(e => e.Status == EnrollmentStatus.Completed),
                CompletionRate = c.Enrollments.Any()
                    ? (double)c.Enrollments.Count(e => e.Status == EnrollmentStatus.Completed) / c.Enrollments.Count * 100
                    : 0,
                AverageRating = c.Reviews.Any() ? c.Reviews.Average(r => r.Rating) : 0,
                Revenue = c.Price * c.Enrollments.Count
            })
            .OrderByDescending(x => x.EnrollmentCount)
            .Take(count)
            .ToListAsync();
    }

    public async Task<List<CompletionRateDto>> GetCompletionRatesAsync() =>
        await _db.Courses
            .Where(c => c.Enrollments.Count >= 5)
            .Select(c => new CompletionRateDto
            {
                CourseId = c.Id,
                Title = c.Title,
                TotalEnrolled = c.Enrollments.Count,
                TotalCompleted = c.Enrollments.Count(e => e.Status == EnrollmentStatus.Completed),
                CompletionRatePercent = c.Enrollments.Any()
                    ? (double)c.Enrollments.Count(e => e.Status == EnrollmentStatus.Completed) / c.Enrollments.Count * 100
                    : 0,
                AverageProgressPercent = c.Enrollments.Any() ? c.Enrollments.Average(e => (double)e.ProgressPercent) : 0
            })
            .OrderByDescending(x => x.CompletionRatePercent)
            .ToListAsync();

    public async Task<List<CategoryRevenueDto>> GetRevenueByCategoryAsync() =>
        await _db.Categories
            .Include(cat => cat.Courses)
                .ThenInclude(c => c.Enrollments)
            .Include(cat => cat.Courses)
                .ThenInclude(c => c.Reviews)
            .Select(cat => new CategoryRevenueDto
            {
                CategoryId = cat.Id,
                CategoryName = cat.Name,
                CourseCount = cat.Courses.Count,
                TotalStudents = cat.Courses.Sum(c => c.Enrollments.Count),
                TotalRevenue = cat.Courses.Sum(c => c.Price * c.Enrollments.Count),
                AverageRating = cat.Courses.Any() && cat.Courses.SelectMany(c => c.Reviews).Any()
                    ? cat.Courses.SelectMany(c => c.Reviews).Average(r => r.Rating)
                    : 0
            })
            .OrderByDescending(x => x.TotalRevenue)
            .ToListAsync();
}

// ===== LESSON REPOSITORY =====
public class LessonRepository : ILessonRepository
{
    private readonly AppDbContext _db;

    public LessonRepository(AppDbContext db) => _db = db;

    public async Task<List<Lesson>> GetByCourseIdAsync(Guid courseId) =>
        await _db.Lessons.Where(l => l.CourseId == courseId).OrderBy(l => l.Order).ToListAsync();

    public async Task<Lesson?> GetByIdAsync(Guid id) => await _db.Lessons.FindAsync(id);

    public async Task<Lesson> CreateAsync(Lesson lesson)
    {
        _db.Lessons.Add(lesson);
        await _db.SaveChangesAsync();
        return lesson;
    }

    public async Task UpdateAsync(Lesson lesson)
    {
        _db.Lessons.Update(lesson);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Lesson lesson)
    {
        _db.Lessons.Remove(lesson);
        await _db.SaveChangesAsync();
    }
}

// ===== ENROLLMENT REPOSITORY =====
public class EnrollmentRepository : IEnrollmentRepository
{
    private readonly AppDbContext _db;

    public EnrollmentRepository(AppDbContext db) => _db = db;

    public async Task<Enrollment?> GetByIdAsync(Guid id) =>
        await _db.Enrollments.Include(e => e.Course).Include(e => e.Student).FirstOrDefaultAsync(e => e.Id == id);

    public async Task<Enrollment?> GetByStudentAndCourseAsync(string studentId, Guid courseId) =>
        await _db.Enrollments.FirstOrDefaultAsync(e => e.StudentId == studentId && e.CourseId == courseId);

    public async Task<PagedResult<EnrollmentDto>> GetAllAsync(int page, int pageSize)
    {
        var total = await _db.Enrollments.CountAsync();
        var items = await _db.Enrollments
            .Include(e => e.Course)
            .Include(e => e.Student)
            .OrderByDescending(e => e.EnrolledAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new EnrollmentDto
            {
                Id = e.Id,
                EnrolledAt = e.EnrolledAt,
                CompletedAt = e.CompletedAt,
                Status = e.Status,
                ProgressPercent = e.ProgressPercent,
                CourseId = e.CourseId,
                CourseTitle = e.Course.Title,
                CourseThumbnailUrl = e.Course.ThumbnailPath != null
                    ? $"/uploads/thumbnails/{System.IO.Path.GetFileName(e.Course.ThumbnailPath)}" : null,
                StudentId = e.StudentId,
                StudentName = e.Student.FullName
            })
            .ToListAsync();

        return PagedResult<EnrollmentDto>.Create(items, total, page, pageSize);
    }

    public async Task<List<EnrollmentDto>> GetByStudentAsync(string studentId) =>
        await _db.Enrollments
            .Include(e => e.Course)
            .Where(e => e.StudentId == studentId)
            .OrderByDescending(e => e.EnrolledAt)
            .Select(e => new EnrollmentDto
            {
                Id = e.Id,
                EnrolledAt = e.EnrolledAt,
                CompletedAt = e.CompletedAt,
                Status = e.Status,
                ProgressPercent = e.ProgressPercent,
                CourseId = e.CourseId,
                CourseTitle = e.Course.Title,
                CourseThumbnailUrl = e.Course.ThumbnailPath != null
                    ? $"/uploads/thumbnails/{System.IO.Path.GetFileName(e.Course.ThumbnailPath)}" : null,
                StudentId = e.StudentId,
                StudentName = ""
            })
            .ToListAsync();

    public async Task<Enrollment> CreateAsync(Enrollment enrollment)
    {
        _db.Enrollments.Add(enrollment);
        await _db.SaveChangesAsync();
        return enrollment;
    }

    public async Task UpdateAsync(Enrollment enrollment)
    {
        _db.Enrollments.Update(enrollment);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Enrollment enrollment)
    {
        _db.Enrollments.Remove(enrollment);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> IsStudentEnrolledAsync(string studentId, Guid courseId) =>
        await _db.Enrollments.AnyAsync(e =>
            e.StudentId == studentId &&
            e.CourseId == courseId &&
            e.Status == EnrollmentStatus.Active);

    public async Task<List<MonthlyEnrollmentDto>> GetMonthlyEnrollmentsAsync(int months)
    {
        var cutoff = DateTime.UtcNow.AddMonths(-months);
        var data = await _db.Enrollments
            .Where(e => e.EnrolledAt >= cutoff)
            .GroupBy(e => new { e.EnrolledAt.Year, e.EnrolledAt.Month })
            .Select(g => new MonthlyEnrollmentDto
            {
                Year = g.Key.Year,
                Month = g.Key.Month,
                NewEnrollments = g.Count(),
                Completions = g.Count(e => e.Status == EnrollmentStatus.Completed),
                Revenue = g.Sum(e => e.Course.Price)
            })
            .OrderBy(x => x.Year).ThenBy(x => x.Month)
            .ToListAsync();

        // Илова кардани номи моҳ
        var monthNames = new[]
        {
            "Январь", "Февраль", "Март", "Апрель", "Май", "Июнь",
            "Июль", "Август", "Сентябрь", "Октябрь", "Ноябрь", "Декабрь"
        };

        foreach (var item in data)
            item.MonthName = monthNames[item.Month - 1];

        return data;
    }

    public async Task<StudentsProgressSummaryDto> GetStudentsProgressSummaryAsync()
    {
        var totalStudents = await _db.Users
            .Where(u => _db.UserRoles
                .Join(_db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, r.Name })
                .Any(x => x.UserId == u.Id && x.Name == "Student"))
            .CountAsync();

        var studentsWithActive = await _db.Enrollments
            .Where(e => e.Status == EnrollmentStatus.Active)
            .Select(e => e.StudentId)
            .Distinct()
            .CountAsync();

        var studentsCompleted = await _db.Enrollments
            .Where(e => e.Status == EnrollmentStatus.Completed)
            .Select(e => e.StudentId)
            .Distinct()
            .CountAsync();

        var studentsEnrolled = await _db.Enrollments
            .Select(e => e.StudentId)
            .Distinct()
            .CountAsync();

        var studentsNever = totalStudents - studentsEnrolled;

        var avgCourses = totalStudents > 0
            ? (double)await _db.Enrollments.CountAsync() / totalStudents
            : 0;

        var top5 = await _db.Enrollments
            .GroupBy(e => new { e.StudentId, e.Student.FullName })
            .Select(g => new StudentProgressDto
            {
                StudentId = g.Key.StudentId,
                FullName = g.Key.FullName,
                CompletedCourses = g.Count(e => e.Status == EnrollmentStatus.Completed),
                ActiveEnrollments = g.Count(e => e.Status == EnrollmentStatus.Active),
                AverageProgress = g.Average(e => (double)e.ProgressPercent)
            })
            .OrderByDescending(s => s.CompletedCourses)
            .Take(5)
            .ToListAsync();

        return new StudentsProgressSummaryDto
        {
            TotalStudents = totalStudents,
            StudentsWithActiveEnrollment = studentsWithActive,
            StudentsCompletedAtLeastOne = studentsCompleted,
            StudentsNeverStarted = Math.Max(0, studentsNever),
            AverageCoursesPerStudent = Math.Round(avgCourses, 2),
            TopActiveStudents = top5
        };
    }
}

// ===== REVIEW REPOSITORY =====
public class ReviewRepository : IReviewRepository
{
    private readonly AppDbContext _db;

    public ReviewRepository(AppDbContext db) => _db = db;

    public async Task<List<ReviewDto>> GetByCourseIdAsync(Guid courseId) =>
        await _db.Reviews
            .Include(r => r.Student)
            .Where(r => r.CourseId == courseId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReviewDto
            {
                Id = r.Id,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt,
                StudentId = r.StudentId,
                StudentName = r.Student.FullName,
                CourseId = r.CourseId
            })
            .ToListAsync();

    public async Task<Review?> GetByIdAsync(Guid id) => await _db.Reviews.FindAsync(id);

    public async Task<Review?> GetByStudentAndCourseAsync(string studentId, Guid courseId) =>
        await _db.Reviews.FirstOrDefaultAsync(r => r.StudentId == studentId && r.CourseId == courseId);

    public async Task<Review> CreateAsync(Review review)
    {
        _db.Reviews.Add(review);
        await _db.SaveChangesAsync();
        return review;
    }

    public async Task UpdateAsync(Review review)
    {
        _db.Reviews.Update(review);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Review review)
    {
        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync();
    }

    public async Task<RatingsDistributionDto> GetRatingsDistributionAsync()
    {
        var distribution = await _db.Reviews
            .GroupBy(r => r.Rating)
            .Select(g => new { Rating = g.Key, Count = g.Count() })
            .ToListAsync();

        var total = distribution.Sum(d => d.Count);
        var avg = total > 0 ? distribution.Sum(d => d.Rating * d.Count) / (double)total : 0;

        return new RatingsDistributionDto
        {
            OneStar = distribution.FirstOrDefault(d => d.Rating == 1)?.Count ?? 0,
            TwoStars = distribution.FirstOrDefault(d => d.Rating == 2)?.Count ?? 0,
            ThreeStars = distribution.FirstOrDefault(d => d.Rating == 3)?.Count ?? 0,
            FourStars = distribution.FirstOrDefault(d => d.Rating == 4)?.Count ?? 0,
            FiveStars = distribution.FirstOrDefault(d => d.Rating == 5)?.Count ?? 0,
            AverageRating = Math.Round(avg, 2),
            TotalReviews = total
        };
    }
}

// ===== STUDENT REPOSITORY =====
public class StudentRepository : IStudentRepository
{
    private readonly AppDbContext _db;

    public StudentRepository(AppDbContext db) => _db = db;

    public async Task<List<ApplicationUser>> GetAllStudentsAsync() =>
        await _db.Users
            .Where(u => _db.UserRoles
                .Join(_db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, r.Name })
                .Any(x => x.UserId == u.Id && x.Name == "Student"))
            .ToListAsync();
}
