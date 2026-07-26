using CibersTest.Data;
using CibersTest.Dtos;
using CibersTest.Models;
using CibersTest.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CibersTest.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = AppRoles.Director)]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public UsersController(
        AppDbContext db,
        UserManager<ApplicationUser> userManager
    )
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpPost]
    public async Task<ActionResult<CurrentUserResponse>> Create(
        CreateUserRequest request
    )
    {
        if (!AppRoles.All.Contains(request.Role))
        {
            return BadRequest(new { message = "Unknown role." });
        }

        if (!await _db.Employees.AnyAsync(
                employee => employee.Id == request.EmployeeId
            ))
        {
            return NotFound(new { message = "Employee was not found." });
        }

        string email = request.Email.Trim().ToLowerInvariant();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            EmployeeId = request.EmployeeId
        };

        IdentityResult result = await _userManager.CreateAsync(
            user,
            request.Password
        );

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                errors = result.Errors.Select(error => error.Description)
            });
        }

        await _userManager.AddToRoleAsync(user, request.Role);
        return Created($"/api/users/{user.Id}", new CurrentUserResponse
        {
            Id = user.Id,
            Email = email,
            EmployeeId = user.EmployeeId,
            Roles = [request.Role]
        });
    }

    [HttpPut("by-employee/{employeeId:int}/password")]
    public async Task<IActionResult> ResetPassword(
        int employeeId,
        ResetPasswordRequest request
    )
    {
        ApplicationUser? user = await _userManager.Users
            .SingleOrDefaultAsync(item => item.EmployeeId == employeeId);

        if (user is null)
        {
            return NotFound(new
            {
                message = "У сотрудника ещё нет учётной записи."
            });
        }

        string token =
            await _userManager.GeneratePasswordResetTokenAsync(user);
        IdentityResult result = await _userManager.ResetPasswordAsync(
            user,
            token,
            request.Password
        );

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                errors = result.Errors.Select(error => error.Description)
            });
        }

        return NoContent();
    }
}
