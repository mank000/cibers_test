using CibersTest.Data;
using CibersTest.Dtos;
using CibersTest.Models;
using Microsoft.EntityFrameworkCore;

namespace CibersTest.Services;

public class ProjectService : IProjectService
{
    private readonly AppDbContext _db;
    private readonly IProjectDocumentService _documentService;

    public ProjectService(
        AppDbContext db,
        IProjectDocumentService documentService
    )
    {
        _db = db;
        _documentService = documentService;
    }

    private static ProjectResponse ToResponse(Project project)
    {
        return new ProjectResponse
        {
            Id = project.Id,
            Name = project.Name,
            CustomerName = project.CustomerName,
            PerformerName = project.PerformerName,
            Priority = project.Priority,
            StartDate = project.StartDate,
            EndDate = project.EndDate,
            ManagerId = project.ManagerId
        };
    }

    public async Task AddEmployeeAsync(int projectId, int employeeId)
    {
        Project? project = await _db.Projects.FindAsync(projectId);
        Employee? employee = await _db.Employees.FindAsync(employeeId);
        ProjectEmployee? projectEmployee = await _db.ProjectEmployees.FindAsync(projectId, employeeId);
        if (project is null)
        {
            throw new KeyNotFoundException("Project was not found.");
        }

        if (employee is null)
        {
            throw new KeyNotFoundException("Employee was not found.");
        }

        if (projectEmployee is not null)
        {
            throw new InvalidOperationException(
                "The employee is already assigned to this project."
            );
        }
        ProjectEmployee chainPE = new ProjectEmployee
        {
            ProjectId = projectId,
            EmployeeId = employeeId,
            Project = project,
            Employee = employee
        };
        await _db.AddAsync(chainPE);
        await _db.SaveChangesAsync();
    }

    public async Task<ProjectResponse> CreateAsync(CreateProjectRequest request)
    {
        string normalizedName = request.Name.Trim();
        string normalizedCustomerName = request.CustomerName.Trim();
        string normalizedPerformerName = request.PerformerName
            .Trim();
        Employee? manager = await _db.Employees.FindAsync(request.ManagerId) ?? throw new KeyNotFoundException("Manager was not found.");
        if (request.EndDate < request.StartDate)
        {
            throw new ArgumentException(
                "End date cannot be earlier than start date."
            );
        }
        var newProject = new Project
        {
            Name = normalizedName,
            CustomerName = normalizedCustomerName,
            PerformerName = normalizedPerformerName,
            Priority = request.Priority,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            ManagerId = request.ManagerId,
            Manager = manager
        };
        await _db.AddAsync(newProject);

        await _db.SaveChangesAsync();

        return ToResponse(newProject);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        Project? project = await _db.Projects.FindAsync(id);
        if (project is null)
        {
            return false;
        }

        _db.Projects.Remove(project);
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException exception)
        {
            throw new InvalidOperationException(
            "The Project cannot be deleted because they are referenced by existing data.",
            exception
            );
        }

        _documentService.DeleteProjectFiles(id);

        return true;
    }

    public async Task<bool> RemoveEmployeeAsync(int projectId, int employeeId)
    {
        Project? project = await _db.Projects.FindAsync(projectId);
        Employee? employee = await _db.Employees.FindAsync(employeeId);
        ProjectEmployee? projectEmployee = await _db.ProjectEmployees.FindAsync(projectId, employeeId);
        if (project is null)
        {
            throw new KeyNotFoundException("Project was not found.");
        }

        if (employee is null)
        {
            throw new KeyNotFoundException("Employee was not found.");
        }
        if (projectEmployee is null)
        {
            return false;
        }
        _db.Remove(projectEmployee);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<IReadOnlyList<ProjectResponse>> GetAllAsync(
        ProjectQueryParameters parameters,
        CurrentUserAccess? access = null
    )
    {
        IQueryable<Project> query = _db.Projects.AsNoTracking();

        if (access is not null && !access.IsDirector)
        {
            if (!access.EmployeeId.HasValue)
            {
                query = query.Where(_ => false);
            }
            else if (access.IsProjectManager)
            {
                query = query.Where(project =>
                    project.ManagerId == access.EmployeeId.Value
                );
            }
            else
            {
                query = query.Where(project =>
                    project.ProjectEmployees.Any(item =>
                        item.EmployeeId == access.EmployeeId.Value
                    )
                );
            }
        }
        query = parameters.SortBy.Trim().ToLowerInvariant() switch
        {
            "name" => parameters.Descending
                ? query.OrderByDescending(project => project.Name)
                : query.OrderBy(project => project.Name),

            "priority" => parameters.Descending
                ? query.OrderByDescending(project => project.Priority)
                : query.OrderBy(project => project.Priority),

            "startdate" => parameters.Descending
                ? query.OrderByDescending(project => project.StartDate)
                : query.OrderBy(project => project.StartDate),

            "enddate" => parameters.Descending
                ? query.OrderByDescending(project => project.EndDate)
                : query.OrderBy(project => project.EndDate),

            _ => parameters.Descending
                ? query.OrderByDescending(project => project.Id)
                : query.OrderBy(project => project.Id)
        };
        if (parameters.StartDateFrom.HasValue)
        {
            query = query.Where(project =>
                project.StartDate >= parameters.StartDateFrom.Value
            );
        }

        if (parameters.StartDateTo.HasValue)
        {
            query = query.Where(project =>
                project.StartDate <= parameters.StartDateTo.Value
            );
        }

        if (parameters.Priority.HasValue)
        {
            query = query.Where(project =>
                project.Priority == parameters.Priority.Value
            );
        }
        return await query
            .Select(project => new ProjectResponse
            {
                Id = project.Id,
                Name = project.Name,
                CustomerName = project.CustomerName,
                PerformerName = project.PerformerName,
                Priority = project.Priority,
                StartDate = project.StartDate,
                EndDate = project.EndDate,
                ManagerId = project.ManagerId
            }).ToListAsync();
    }

    public async Task<IReadOnlyList<EmployeeResponse>> GetEmployeesAsync(
        int projectId
    )
    {
        if (!await _db.Projects.AnyAsync(project =>
                project.Id == projectId
            ))
        {
            throw new KeyNotFoundException("Project was not found.");
        }

        return await _db.ProjectEmployees
            .AsNoTracking()
            .Where(item => item.ProjectId == projectId)
            .OrderBy(item => item.Employee.Surname)
            .ThenBy(item => item.Employee.Name)
            .Select(item => new EmployeeResponse
            {
                Id = item.Employee.Id,
                Name = item.Employee.Name,
                Surname = item.Employee.Surname,
                MiddleName = item.Employee.MiddleName,
                Email = item.Employee.Email
            })
            .ToListAsync();
    }

    public async Task<ProjectResponse?> GetByIdAsync(int id)
    {
        return await _db.Projects
            .AsNoTracking()
            .Select(project => new ProjectResponse
            {
                Id = project.Id,
                Name = project.Name,
                CustomerName = project.CustomerName,
                PerformerName = project.PerformerName,
                Priority = project.Priority,
                StartDate = project.StartDate,
                EndDate = project.EndDate,
                ManagerId = project.ManagerId
            })
            .Where(Project => Project.Id == id)
            .SingleOrDefaultAsync();
    }

    public async Task<ProjectResponse?> UpdateAsync(int id, UpdateProjectRequest request)
    {
        Project? project = await _db.Projects.FindAsync(id);
        if (project is null)
        {
            return null;
        }
        string normalizedName = request.Name.Trim();
        string normalizedCustomerName = request.CustomerName.Trim();
        string normalizedPerformerName = request.PerformerName
            .Trim();
        Employee? manager = await _db.Employees.FindAsync(request.ManagerId) ?? throw new KeyNotFoundException("Manager was not found.");
        if (request.EndDate < request.StartDate)
        {
            throw new ArgumentException(
                "End date cannot be earlier than start date."
            );
        }

        project.Name = normalizedName;
        project.CustomerName = normalizedCustomerName;
        project.PerformerName = normalizedPerformerName;
        project.Priority = request.Priority;
        project.StartDate = request.StartDate;
        project.EndDate = request.EndDate;
        project.ManagerId = request.ManagerId;
        project.Manager = manager;

        await _db.SaveChangesAsync();

        return ToResponse(project);
    }



}
