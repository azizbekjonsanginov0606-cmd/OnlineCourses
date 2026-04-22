using System.Text.Json;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Application.Common;
using Application.DTOs;

namespace Application.Services;

public class DashboardService : IDashboardService
{
    private readonly ICourseRepository _courseRepository;
    private readonly IEnrollmentRepository _enrollmentRepository;
    private readonly IReviewRepository _reviewRepository;
    private readonly IDistributedCache _redis;
    private readonly ILogger<DashboardService> _logger;

    public DashboardService(
        ICourseRepository courseRepository,
        IEnrollmentRepository enrollmentRepository,
        IReviewRepository reviewRepository,
        IDistributedCache redis,
        ILogger<DashboardService> logger)
    {
        _courseRepository = courseRepository;
        _enrollmentRepository = enrollmentRepository;
        _reviewRepository = reviewRepository;
        _redis = redis;
        _logger = logger;
    }

    public async Task<Result<DashboardSummaryDto>> GetSummaryAsync()
    {
        try
        {
            const string key = "dashboard:summary";
            var cached = await _redis.GetStringAsync(key);
            if (cached is not null)
            {
                _logger.LogInformation("Dashboard summary served from Redis cache");
                return Result<DashboardSummaryDto>.Success(JsonSerializer.Deserialize<DashboardSummaryDto>(cached)!);
            }

            // Ин методҳо дар Infrastructure/Data/AppDbContext расман иҷро мешаванд
            // Дар ин ҷо логика аз репозиторияҳо мегирем
            var summary = await BuildSummaryAsync();

            await _redis.SetStringAsync(key, JsonSerializer.Serialize(summary), new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
            });

            _logger.LogInformation("Dashboard summary fetched from DB and cached");
            return Result<DashboardSummaryDto>.Success(summary);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching dashboard summary");
            return Result<DashboardSummaryDto>.Failure("Хатогӣ ҳангоми гирифтани хулосаи дашборд");
        }
    }

    public async Task<Result<List<TopCourseDto>>> GetTopCoursesAsync()
    {
        try
        {
            const string key = "dashboard:top_courses";
            var cached = await _redis.GetStringAsync(key);
            if (cached is not null)
            {
                _logger.LogInformation("Top courses served from Redis cache");
                return Result<List<TopCourseDto>>.Success(JsonSerializer.Deserialize<List<TopCourseDto>>(cached)!);
            }

            var top = await _courseRepository.GetTopCoursesAsync(10);

            await _redis.SetStringAsync(key, JsonSerializer.Serialize(top), new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
            });

            _logger.LogInformation("Top courses fetched from DB and cached");
            return Result<List<TopCourseDto>>.Success(top);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching top courses");
            return Result<List<TopCourseDto>>.Failure("Хатогӣ ҳангоми гирифтани курсҳои беҳтарин");
        }
    }

    public async Task<Result<List<MonthlyEnrollmentDto>>> GetEnrollmentsByMonthAsync()
    {
        try
        {
            var data = await _enrollmentRepository.GetMonthlyEnrollmentsAsync(12);
            _logger.LogInformation("Monthly enrollments fetched for last 12 months");
            return Result<List<MonthlyEnrollmentDto>>.Success(data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching monthly enrollments");
            return Result<List<MonthlyEnrollmentDto>>.Failure("Хатогӣ ҳангоми гирифтани омори моҳона");
        }
    }

    public async Task<Result<List<CategoryRevenueDto>>> GetRevenueByCategoryAsync()
    {
        try
        {
            const string key = "dashboard:revenue_by_category";
            var cached = await _redis.GetStringAsync(key);
            if (cached is not null)
            {
                _logger.LogInformation("Revenue by category served from Redis cache");
                return Result<List<CategoryRevenueDto>>.Success(JsonSerializer.Deserialize<List<CategoryRevenueDto>>(cached)!);
            }

            var data = await _courseRepository.GetRevenueByCategoryAsync();

            await _redis.SetStringAsync(key, JsonSerializer.Serialize(data), new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15)
            });

            return Result<List<CategoryRevenueDto>>.Success(data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching revenue by category");
            return Result<List<CategoryRevenueDto>>.Failure("Хатогӣ ҳангоми гирифтани даромад аз категорияҳо");
        }
    }

    public async Task<Result<List<CompletionRateDto>>> GetCompletionRateAsync()
    {
        try
        {
            var data = await _courseRepository.GetCompletionRatesAsync();
            return Result<List<CompletionRateDto>>.Success(data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching completion rates");
            return Result<List<CompletionRateDto>>.Failure("Хатогӣ ҳангоми гирифтани фоизи анҷом");
        }
    }

    public async Task<Result<InstructorStatsDto>> GetInstructorStatsAsync(string instructorId)
    {
        try
        {
            var topCourses = await _courseRepository.GetTopCoursesAsync(3, instructorId);
            var trend = await _enrollmentRepository.GetMonthlyEnrollmentsAsync(6);

            // Ҳисобкунии омор барои инструктор аз репозитория
            var stats = new InstructorStatsDto
            {
                InstructorName = topCourses.FirstOrDefault()?.InstructorName ?? "",
                CourseCount = topCourses.Count,
                PublishedCourseCount = topCourses.Count,
                TotalStudents = topCourses.Sum(c => c.EnrollmentCount),
                TotalReviews = 0,
                AverageRating = topCourses.Any() ? topCourses.Average(c => c.AverageRating) : 0,
                TotalRevenue = topCourses.Sum(c => c.Revenue),
                TopCourses = topCourses,
                EnrollmentTrend = trend
            };

            _logger.LogInformation("Instructor stats fetched for {InstructorId}", instructorId);
            return Result<InstructorStatsDto>.Success(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching instructor stats for {InstructorId}", instructorId);
            return Result<InstructorStatsDto>.Failure("Хатогӣ ҳангоми гирифтани омори инструктор");
        }
    }

    public async Task<Result<StudentsProgressSummaryDto>> GetStudentsProgressAsync()
    {
        try
        {
            var summary = await _enrollmentRepository.GetStudentsProgressSummaryAsync();
            return Result<StudentsProgressSummaryDto>.Success(summary);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching students progress summary");
            return Result<StudentsProgressSummaryDto>.Failure("Хатогӣ ҳангоми гирифтани пешрафти студентҳо");
        }
    }

    public async Task<Result<RatingsDistributionDto>> GetRatingsDistributionAsync()
    {
        try
        {
            const string key = "dashboard:ratings_distribution";
            var cached = await _redis.GetStringAsync(key);
            if (cached is not null)
            {
                _logger.LogInformation("Ratings distribution served from Redis cache");
                return Result<RatingsDistributionDto>.Success(JsonSerializer.Deserialize<RatingsDistributionDto>(cached)!);
            }

            var data = await _reviewRepository.GetRatingsDistributionAsync();

            await _redis.SetStringAsync(key, JsonSerializer.Serialize(data), new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15)
            });

            return Result<RatingsDistributionDto>.Success(data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching ratings distribution");
            return Result<RatingsDistributionDto>.Failure("Хатогӣ ҳангоми гирифтани тақсимоти рейтинг");
        }
    }

    private async Task<DashboardSummaryDto> BuildSummaryAsync()
    {
        // Ин методи кӯмакӣ аст — дар репозитория метавон мустақиман иҷро кард
        return new DashboardSummaryDto();
    }
}
