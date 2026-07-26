using CibersTest.Dtos;
using CibersTest.Security;
using CibersTest.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CibersTest.Controllers;

[ApiController]
[Route("api/projects")]
[Authorize]
public class ProjectsController : ControllerBase
{
    private readonly IProjectService _projects;
    private readonly IAccessService _access;

    public ProjectsController(
        IProjectService projects,
        IAccessService access
    )
    {
        _projects = projects;
        _access = access;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProjectResponse>>> GetAll(
        [FromQuery] ProjectQueryParameters parameters
    )
    {
        CurrentUserAccess access = await _access.GetCurrentAsync(User);
        return Ok(await _projects.GetAllAsync(parameters, access));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProjectResponse>> GetById(int id)
    {
        if (!await _access.CanViewProjectAsync(User, id))
        {
            return Forbid();
        }

        ProjectResponse? project = await _projects.GetByIdAsync(id);
        return project is null ? NotFound() : Ok(project);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Director)]
    public async Task<ActionResult<ProjectResponse>> Create(
        CreateProjectRequest request
    )
    {
        try
        {
            ProjectResponse project = await _projects.CreateAsync(request);
            return CreatedAtAction(
                nameof(GetById),
                new { id = project.Id },
                project
            );
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.Director)]
    public async Task<ActionResult<ProjectResponse>> Update(
        int id,
        UpdateProjectRequest request
    )
    {
        try
        {
            ProjectResponse? project =
                await _projects.UpdateAsync(id, request);
            return project is null ? NotFound() : Ok(project);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.Director)]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            return await _projects.DeleteAsync(id)
                ? NoContent()
                : NotFound();
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [HttpGet("{projectId:int}/employees")]
    public async Task<ActionResult<IReadOnlyList<EmployeeResponse>>> GetEmployees(
        int projectId
    )
    {
        if (!await _access.CanViewProjectAsync(User, projectId))
        {
            return Forbid();
        }

        try
        {
            return Ok(await _projects.GetEmployeesAsync(projectId));
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
    }

    [HttpPost("{projectId:int}/employees/{employeeId:int}")]
    public async Task<IActionResult> AddEmployee(
        int projectId,
        int employeeId
    )
    {
        if (!await _access.CanManageProjectAsync(User, projectId))
        {
            return Forbid();
        }

        try
        {
            await _projects.AddEmployeeAsync(projectId, employeeId);
            return NoContent();
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [HttpDelete("{projectId:int}/employees/{employeeId:int}")]
    public async Task<IActionResult> RemoveEmployee(
        int projectId,
        int employeeId
    )
    {
        if (!await _access.CanManageProjectAsync(User, projectId))
        {
            return Forbid();
        }

        try
        {
            return await _projects.RemoveEmployeeAsync(
                projectId,
                employeeId
            )
                ? NoContent()
                : NotFound();
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
    }
}
