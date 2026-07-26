using CibersTest.Dtos;
using CibersTest.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CibersTest.Controllers;

[ApiController]
[Route("api/tasks")]
[Authorize]
public class ProjectTasksController : ControllerBase
{
    private readonly IProjectTaskService _tasks;
    private readonly IAccessService _access;

    public ProjectTasksController(
        IProjectTaskService tasks,
        IAccessService access
    )
    {
        _tasks = tasks;
        _access = access;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProjectTaskResponse>>> GetAll(
        [FromQuery] ProjectTaskQueryParameters parameters
    )
    {
        CurrentUserAccess access = await _access.GetCurrentAsync(User);
        return Ok(await _tasks.GetAllAsync(parameters, access));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProjectTaskResponse>> GetById(int id)
    {
        if (!await _access.CanViewTaskAsync(User, id))
        {
            return Forbid();
        }

        ProjectTaskResponse? task = await _tasks.GetByIdAsync(id);
        return task is null ? NotFound() : Ok(task);
    }

    [HttpPost]
    public async Task<ActionResult<ProjectTaskResponse>> Create(
        CreateProjectTaskRequest request
    )
    {
        CurrentUserAccess access = await _access.GetCurrentAsync(User);
        if (!access.EmployeeId.HasValue)
        {
            return BadRequest(new
            {
                message = "The account is not linked to an employee."
            });
        }

        if (!await _access.CanManageProjectAsync(User, request.ProjectId))
        {
            return Forbid();
        }

        try
        {
            ProjectTaskResponse task = await _tasks.CreateAsync(
                request,
                access.EmployeeId.Value
            );
            return CreatedAtAction(
                nameof(GetById),
                new { id = task.Id },
                task
            );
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

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProjectTaskResponse>> Update(
        int id,
        UpdateProjectTaskRequest request
    )
    {
        if (!await _access.CanManageTaskAsync(User, id))
        {
            return Forbid();
        }

        try
        {
            ProjectTaskResponse? task = await _tasks.UpdateAsync(id, request);
            return task is null ? NotFound() : Ok(task);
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

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<ProjectTaskResponse>> UpdateStatus(
        int id,
        UpdateTaskStatusRequest request
    )
    {
        if (!await _access.CanChangeTaskStatusAsync(User, id))
        {
            return Forbid();
        }

        ProjectTaskResponse? task =
            await _tasks.UpdateStatusAsync(id, request.Status);
        return task is null ? NotFound() : Ok(task);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _access.CanManageTaskAsync(User, id))
        {
            return Forbid();
        }

        return await _tasks.DeleteAsync(id) ? NoContent() : NotFound();
    }
}
