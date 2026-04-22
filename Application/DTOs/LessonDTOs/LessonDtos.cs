using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.LessonDTOs;

public class CreateLessonDto
{
    [Required, MaxLength(300)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int Order { get; set; }

    [Range(1, int.MaxValue)]
    public int DurationMinutes { get; set; }
}

public class UpdateLessonDto
{
    [MaxLength(300)]
    public string? Title { get; set; }
    public string? Content { get; set; }
    public int? Order { get; set; }
    public int? DurationMinutes { get; set; }
}

public class LessonDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public int Order { get; set; }
    public int DurationMinutes { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid CourseId { get; set; }
}
