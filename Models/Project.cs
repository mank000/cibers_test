namespace CibersTest.Models;

public class Project
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string CustomerName { get; set; }
    public required string PerformerName { get; set; }
    public int Priority { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public required Employee Manager { get; set; }
    public int ManagerId { get; set; }
    public ICollection<ProjectEmployee> ProjectEmployees { get; set; } = [];
    public ICollection<ProjectTask> ProjectTasks { get; set; } = [];
    public ICollection<ProjectDocument> Documents { get; set; } = [];
}

