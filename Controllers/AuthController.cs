using CibersTest.Dtos;
using CibersTest.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CibersTest.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;

    public AuthController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager
    )
    {
        _signInManager = signInManager;
        _userManager = userManager;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<CurrentUserResponse>> Login(
        LoginRequest request
    )
    {
        string email = request.Email.Trim().ToLowerInvariant();
        ApplicationUser? user = await _userManager.FindByEmailAsync(email);

        if (user is null)
        {
            return Unauthorized(new { message = "Invalid credentials." });
        }

        Microsoft.AspNetCore.Identity.SignInResult result =
            await _signInManager.PasswordSignInAsync(
            user,
            request.Password,
            isPersistent: false,
            lockoutOnFailure: true
        );

        if (!result.Succeeded)
        {
            return Unauthorized(new { message = "Invalid credentials." });
        }

        return Ok(await ToResponseAsync(user));
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<CurrentUserResponse>> Me()
    {
        ApplicationUser? user = await _userManager.GetUserAsync(User);
        return user is null
            ? Unauthorized()
            : Ok(await ToResponseAsync(user));
    }

    private async Task<CurrentUserResponse> ToResponseAsync(
        ApplicationUser user
    )
    {
        IList<string> roles = await _userManager.GetRolesAsync(user);
        return new CurrentUserResponse
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            EmployeeId = user.EmployeeId,
            Roles = roles.ToArray()
        };
    }
}
