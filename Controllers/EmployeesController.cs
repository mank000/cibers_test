using CibersTest.Dtos;
using CibersTest.Services;
using CibersTest.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CibersTest.Controllers;

[ApiController]
[Route("api/employees")]
[Authorize]
public class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _employeeService;

    public EmployeesController(IEmployeeService employeeService)
    {
        _employeeService = employeeService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EmployeeResponse>>> GetAll()
    {
        IReadOnlyList<EmployeeResponse> employees =
            await _employeeService.GetAllAsync();

        return Ok(employees);
    }
    [HttpGet("{id:int}")]
    public async Task<ActionResult<EmployeeResponse>> GetById(int id)
    {
        EmployeeResponse? employee = await _employeeService.GetByIdAsync(id);
        if (employee is null)
        {
            return NotFound();
        }
        return employee;
    }
    [HttpPost]
    [Authorize(Roles = AppRoles.Director)]
    public async Task<ActionResult<EmployeeResponse>> CreateAsync(CreateEmployeeRequest request)
    {
        try
        {
            EmployeeResponse employee = await _employeeService.CreateAsync(request);
            return CreatedAtAction(
                nameof(GetById),
                new { id = employee.Id },
                employee
            );
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new
            {
                message = exception.Message
            });
        }
    }
    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.Director)]
    public async Task<ActionResult<EmployeeResponse>> UpdateAsync(int id, UpdateEmployeeRequest request)
    {
        try
        {
            EmployeeResponse? employee = await _employeeService.UpdateAsync(id, request);
            if (employee is null)
            {
                return NotFound();
            }
            return Ok(employee);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new
            {
                message = exception.Message
            });
        }
    }
    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.Director)]
    public async Task<IActionResult> DeleteAsync(int id)
    {
        try
        {
            bool successDelete = await _employeeService.DeleteAsync(id);
            if (successDelete)
            {
                return NoContent();
            }
            return NotFound();
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new
            {
                message = exception.Message
            });
        }
    }
    [HttpGet("search")]
    public async Task<ActionResult<IReadOnlyList<EmployeeResponse>>> Search(
    [FromQuery] string? query,
    [FromQuery] int limit = 20)
    {
        return Ok(await _employeeService.SearchAsync(query, limit));
    }
}
