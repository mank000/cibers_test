using System.ComponentModel.DataAnnotations;
using CibersTest.Models;

namespace CibersTest.Dtos;

public class CreateProjectTaskRequest
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int ProjectId { get; set; }

    public int? AssigneeId { get; set; }
    public string? Comment { get; set; }
    public int Priority { get; set; }
}

public class UpdateProjectTaskRequest
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    public int? AssigneeId { get; set; }
    public string? Comment { get; set; }
    public int Priority { get; set; }
    public ProjectTaskStatus Status { get; set; }
}

public class UpdateTaskStatusRequest
{
    public ProjectTaskStatus Status { get; set; }
}

public class ProjectTaskQueryParameters
{
    public int? ProjectId { get; set; }
    public int? AssigneeId { get; set; }
    public ProjectTaskStatus? Status { get; set; }
    public string SortBy { get; set; } = "id";
    public bool Descending { get; set; }
}

public class ProjectTaskResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int AuthorId { get; set; }
    public int? AssigneeId { get; set; }
    public ProjectTaskStatus Status { get; set; }
    public string? Comment { get; set; }
    public int Priority { get; set; }
    public int ProjectId { get; set; }
}
