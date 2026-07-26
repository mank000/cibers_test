using CibersTest.Data;
using CibersTest.Dtos;
using CibersTest.Models;
using Microsoft.EntityFrameworkCore;

namespace CibersTest.Services;

public class ProjectTaskService : IProjectTaskService
{
    private readonly AppDbContext _db;

    public ProjectTaskService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ProjectTaskResponse>> GetAllAsync(
        ProjectTaskQueryParameters parameters,
        CurrentUserAccess access
    )
    {
        IQueryable<ProjectTask> query = _db.Tasks.AsNoTracking();

        if (!access.IsDirector)
        {
            if (!access.EmployeeId.HasValue)
            {
                query = query.Where(_ => false);
            }
            else if (access.IsProjectManager)
            {
                query = query.Where(task =>
                    task.Project.ManagerId == access.EmployeeId.Value
                );
            }
            else
            {
                query = query.Where(task =>
                    task.AssigneeId == access.EmployeeId.Value
                );
            }
        }

        if (parameters.ProjectId.HasValue)
        {
            query = query.Where(task =>
                task.ProjectId == parameters.ProjectId.Value
            );
        }

        if (parameters.AssigneeId.HasValue)
        {
            query = query.Where(task =>
                task.AssigneeId == parameters.AssigneeId.Value
            );
        }

        if (parameters.Status.HasValue)
        {
            query = query.Where(task =>
                task.Status == parameters.Status.Value
            );
        }

        query = parameters.SortBy.Trim().ToLowerInvariant() switch
        {
            "name" => parameters.Descending
                ? query.OrderByDescending(task => task.Name)
                : query.OrderBy(task => task.Name),
            "priority" => parameters.Descending
                ? query.OrderByDescending(task => task.Priority)
                : query.OrderBy(task => task.Priority),
            "status" => parameters.Descending
                ? query.OrderByDescending(task => task.Status)
                : query.OrderBy(task => task.Status),
            _ => parameters.Descending
                ? query.OrderByDescending(task => task.Id)
                : query.OrderBy(task => task.Id)
        };

        return await query
            .Select(task => new ProjectTaskResponse
            {
                Id = task.Id,
                Name = task.Name,
                AuthorId = task.AuthorId,
                AssigneeId = task.AssigneeId,
                Status = task.Status,
                Comment = task.Comment,
                Priority = task.Priority,
                ProjectId = task.ProjectId
            })
            .ToListAsync();
    }

    public async Task<ProjectTaskResponse?> GetByIdAsync(int id)
    {
        return await _db.Tasks
            .AsNoTracking()
            .Where(task => task.Id == id)
            .Select(task => new ProjectTaskResponse
            {
                Id = task.Id,
                Name = task.Name,
                AuthorId = task.AuthorId,
                AssigneeId = task.AssigneeId,
                Status = task.Status,
                Comment = task.Comment,
                Priority = task.Priority,
                ProjectId = task.ProjectId
            })
            .SingleOrDefaultAsync();
    }

    public async Task<ProjectTaskResponse> CreateAsync(
        CreateProjectTaskRequest request,
        int authorId
    )
    {
        Project? project = await _db.Projects.FindAsync(request.ProjectId)
            ?? throw new KeyNotFoundException("Project was not found.");
        Employee? author = await _db.Employees.FindAsync(authorId)
            ?? throw new KeyNotFoundException("Author was not found.");
        Employee? assignee = await GetAssigneeAsync(
            request.ProjectId,
            request.AssigneeId
        );

        var task = new ProjectTask
        {
            Name = request.Name.Trim(),
            ProjectId = project.Id,
            Project = project,
            AuthorId = author.Id,
            Author = author,
            AssigneeId = assignee?.Id,
            Assignee = assignee,
            Status = ProjectTaskStatus.ToDo,
            Comment = request.Comment?.Trim(),
            Priority = request.Priority
        };

        _db.Tasks.Add(task);
        await _db.SaveChangesAsync();
        return ToResponse(task);
    }

    public async Task<ProjectTaskResponse?> UpdateAsync(
        int id,
        UpdateProjectTaskRequest request
    )
    {
        ProjectTask? task = await _db.Tasks.FindAsync(id);

        if (task is null)
        {
            return null;
        }

        Employee? assignee = await GetAssigneeAsync(
            task.ProjectId,
            request.AssigneeId
        );

        task.Name = request.Name.Trim();
        task.AssigneeId = assignee?.Id;
        task.Assignee = assignee;
        task.Comment = request.Comment?.Trim();
        task.Priority = request.Priority;
        task.Status = request.Status;

        await _db.SaveChangesAsync();
        return ToResponse(task);
    }

    public async Task<ProjectTaskResponse?> UpdateStatusAsync(
        int id,
        ProjectTaskStatus status
    )
    {
        ProjectTask? task = await _db.Tasks.FindAsync(id);

        if (task is null)
        {
            return null;
        }

        task.Status = status;
        await _db.SaveChangesAsync();
        return ToResponse(task);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        ProjectTask? task = await _db.Tasks.FindAsync(id);

        if (task is null)
        {
            return false;
        }

        _db.Tasks.Remove(task);
        await _db.SaveChangesAsync();
        return true;
    }

    private async Task<Employee?> GetAssigneeAsync(
        int projectId,
        int? assigneeId
    )
    {
        if (!assigneeId.HasValue)
        {
            return null;
        }

        Employee? assignee = await _db.Employees.FindAsync(
            assigneeId.Value
        );

        if (assignee is null)
        {
            throw new KeyNotFoundException("Assignee was not found.");
        }

        bool belongsToProject = await _db.ProjectEmployees.AnyAsync(item =>
            item.ProjectId == projectId &&
            item.EmployeeId == assigneeId.Value
        );

        if (!belongsToProject)
        {
            throw new InvalidOperationException(
                "Assignee must be a member of the project."
            );
        }

        return assignee;
    }

    private static ProjectTaskResponse ToResponse(ProjectTask task)
    {
        return new ProjectTaskResponse
        {
            Id = task.Id,
            Name = task.Name,
            AuthorId = task.AuthorId,
            AssigneeId = task.AssigneeId,
            Status = task.Status,
            Comment = task.Comment,
            Priority = task.Priority,
            ProjectId = task.ProjectId
        };
    }

}
