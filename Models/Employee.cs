namespace CibersTest.Models;

public class Employee
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Surname { get; set; }
    public string? MiddleName { get; set; } // Some people may not have a middle name.
    public required string Email { get; set; }
    public ICollection<ProjectEmployee> ProjectEmployees { get; set; } = [];
}