// A table implementing a many-to-many relationship between employees and projects.
namespace CibersTest.Models;

public class ProjectEmployee
{
    public int ProjectId { get; set; }
    public int EmployeeId { get; set; }
    public required Project Project { get; set; }
    public required Employee Employee { get; set; }
}