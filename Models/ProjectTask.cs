namespace CibersTest.Models;

public enum ProjectTaskStatus
{
    ToDo,
    InProgress,
    Done
}

public class ProjectTask
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required Employee Author { get; set; }
    public int AuthorId { get; set; }
    public Employee? Assignee { get; set; }
    public int? AssigneeId { get; set; }
    public ProjectTaskStatus Status { get; set; }
    public string? Comment { get; set; }
    public int Priority { get; set; }
    public required Project Project { get; set; }
    public int ProjectId { get; set; }
}