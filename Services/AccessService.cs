using System.Security.Claims;
using CibersTest.Data;
using CibersTest.Models;
using CibersTest.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CibersTest.Services;

public record CurrentUserAccess(
    bool IsDirector,
    bool IsProjectManager,
    int? EmployeeId
);

public interface IAccessService
{
    Task<CurrentUserAccess> GetCurrentAsync(ClaimsPrincipal principal);
    Task<bool> CanViewProjectAsync(
        ClaimsPrincipal principal,
        int projectId
    );
    Task<bool> CanManageProjectAsync(
        ClaimsPrincipal principal,
        int projectId
    );
    Task<bool> CanViewTaskAsync(
        ClaimsPrincipal principal,
        int taskId
    );
    Task<bool> CanManageTaskAsync(
        ClaimsPrincipal principal,
        int taskId
    );
    Task<bool> CanChangeTaskStatusAsync(
        ClaimsPrincipal principal,
        int taskId
    );
}

public class AccessService : IAccessService
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public AccessService(
        AppDbContext db,
        UserManager<ApplicationUser> userManager
    )
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<CurrentUserAccess> GetCurrentAsync(
        ClaimsPrincipal principal
    )
    {
        ApplicationUser? user = await _userManager.GetUserAsync(principal);
        return new CurrentUserAccess(
            principal.IsInRole(AppRoles.Director),
            principal.IsInRole(AppRoles.ProjectManager),
            user?.EmployeeId
        );
    }

    public async Task<bool> CanViewProjectAsync(
        ClaimsPrincipal principal,
        int projectId
    )
    {
        CurrentUserAccess access = await GetCurrentAsync(principal);

        if (access.IsDirector)
        {
            return true;
        }

        if (!access.EmployeeId.HasValue)
        {
            return false;
        }

        if (access.IsProjectManager)
        {
            return await _db.Projects.AnyAsync(project =>
                project.Id == projectId &&
                project.ManagerId == access.EmployeeId.Value
            );
        }

        return await _db.ProjectEmployees.AnyAsync(item =>
            item.ProjectId == projectId &&
            item.EmployeeId == access.EmployeeId.Value
        );
    }

    public async Task<bool> CanManageProjectAsync(
        ClaimsPrincipal principal,
        int projectId
    )
    {
        CurrentUserAccess access = await GetCurrentAsync(principal);
        return access.IsDirector ||
            access.IsProjectManager &&
            access.EmployeeId.HasValue &&
            await _db.Projects.AnyAsync(project =>
                project.Id == projectId &&
                project.ManagerId == access.EmployeeId.Value
            );
    }

    public async Task<bool> CanViewTaskAsync(
        ClaimsPrincipal principal,
        int taskId
    )
    {
        CurrentUserAccess access = await GetCurrentAsync(principal);

        if (access.IsDirector)
        {
            return true;
        }

        if (!access.EmployeeId.HasValue)
        {
            return false;
        }

        if (access.IsProjectManager)
        {
            return await _db.Tasks.AnyAsync(task =>
                task.Id == taskId &&
                task.Project.ManagerId == access.EmployeeId.Value
            );
        }

        return await _db.Tasks.AnyAsync(task =>
            task.Id == taskId &&
            task.AssigneeId == access.EmployeeId.Value
        );
    }

    public Task<bool> CanManageTaskAsync(
        ClaimsPrincipal principal,
        int taskId
    )
    {
        return CanManageTaskCoreAsync(principal, taskId);
    }

    public async Task<bool> CanChangeTaskStatusAsync(
        ClaimsPrincipal principal,
        int taskId
    )
    {
        if (await CanManageTaskCoreAsync(principal, taskId))
        {
            return true;
        }

        CurrentUserAccess access = await GetCurrentAsync(principal);
        return access.EmployeeId.HasValue &&
            await _db.Tasks.AnyAsync(task =>
                task.Id == taskId &&
                task.AssigneeId == access.EmployeeId.Value
            );
    }

    private async Task<bool> CanManageTaskCoreAsync(
        ClaimsPrincipal principal,
        int taskId
    )
    {
        CurrentUserAccess access = await GetCurrentAsync(principal);

        if (access.IsDirector)
        {
            return true;
        }

        return access.IsProjectManager &&
            access.EmployeeId.HasValue &&
            await _db.Tasks.AnyAsync(task =>
                task.Id == taskId &&
                task.Project.ManagerId == access.EmployeeId.Value
            );
    }
}
