using CibersTest.Dtos;
using CibersTest.Models;
using CibersTest.Services;

namespace CibersTest.Tests;

public class ProjectTaskServiceTests
{
    [Fact]
    public async Task CreateAsync_WhenAssigneeIsNotProjectMember_Throws()
    {
        await using TestDatabase database =
            await TestDatabase.CreateAsync();
        (Project project, Employee manager, Employee assignee) =
            await SeedProjectAsync(database);
        var service = new ProjectTaskService(database.Context);

        InvalidOperationException exception =
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.CreateAsync(
                    new CreateProjectTaskRequest
                    {
                        Name = "Prepare API",
                        ProjectId = project.Id,
                        AssigneeId = assignee.Id,
                        Priority = 3
                    },
                    manager.Id
                )
            );

        Assert.Contains("member of the project", exception.Message);
        Assert.Empty(database.Context.Tasks);
    }

    [Fact]
    public async Task CreateAsync_ForProjectMember_CreatesToDoTask()
    {
        await using TestDatabase database =
            await TestDatabase.CreateAsync();
        (Project project, Employee manager, Employee assignee) =
            await SeedProjectAsync(database);
        database.Context.ProjectEmployees.Add(new ProjectEmployee
        {
            ProjectId = project.Id,
            EmployeeId = assignee.Id,
            Project = project,
            Employee = assignee
        });
        await database.Context.SaveChangesAsync();
        var service = new ProjectTaskService(database.Context);

        ProjectTaskResponse result = await service.CreateAsync(
            new CreateProjectTaskRequest
            {
                Name = "  Prepare API  ",
                ProjectId = project.Id,
                AssigneeId = assignee.Id,
                Comment = "  First version  ",
                Priority = 3
            },
            manager.Id
        );

        Assert.Equal("Prepare API", result.Name);
        Assert.Equal("First version", result.Comment);
        Assert.Equal(ProjectTaskStatus.ToDo, result.Status);
        Assert.Equal(assignee.Id, result.AssigneeId);
        Assert.Single(database.Context.Tasks);
    }

    [Fact]
    public async Task GetAllAsync_ForEmployee_ReturnsOnlyAssignedTasks()
    {
        await using TestDatabase database =
            await TestDatabase.CreateAsync();
        (Project project, Employee manager, Employee assignee) =
            await SeedProjectAsync(database);
        var other = new Employee
        {
            Name = "Other",
            Surname = "Employee",
            Email = "other@example.com"
        };
        database.Context.Employees.Add(other);
        await database.Context.SaveChangesAsync();

        database.Context.Tasks.AddRange(
            CreateTask("Assigned", project, manager, assignee),
            CreateTask("Not assigned", project, manager, other)
        );
        await database.Context.SaveChangesAsync();
        var service = new ProjectTaskService(database.Context);

        IReadOnlyList<ProjectTaskResponse> result =
            await service.GetAllAsync(
                new ProjectTaskQueryParameters(),
                new CurrentUserAccess(false, false, assignee.Id)
            );

        ProjectTaskResponse task = Assert.Single(result);
        Assert.Equal("Assigned", task.Name);
    }

    private static async Task<(
        Project Project,
        Employee Manager,
        Employee Assignee
    )> SeedProjectAsync(TestDatabase database)
    {
        var manager = new Employee
        {
            Name = "Mila",
            Surname = "Manager",
            Email = "manager@example.com"
        };
        var assignee = new Employee
        {
            Name = "Evan",
            Surname = "Employee",
            Email = "employee@example.com"
        };
        database.Context.Employees.AddRange(manager, assignee);
        await database.Context.SaveChangesAsync();

        var project = new Project
        {
            Name = "Test project",
            CustomerName = "Customer",
            PerformerName = "CIBERS",
            Priority = 1,
            StartDate = new DateOnly(2026, 1, 1),
            EndDate = new DateOnly(2026, 2, 1),
            ManagerId = manager.Id,
            Manager = manager
        };
        database.Context.Projects.Add(project);
        await database.Context.SaveChangesAsync();
        return (project, manager, assignee);
    }

    private static ProjectTask CreateTask(
        string name,
        Project project,
        Employee author,
        Employee assignee
    )
    {
        return new ProjectTask
        {
            Name = name,
            ProjectId = project.Id,
            Project = project,
            AuthorId = author.Id,
            Author = author,
            AssigneeId = assignee.Id,
            Assignee = assignee,
            Status = ProjectTaskStatus.ToDo,
            Priority = 1
        };
    }
}
