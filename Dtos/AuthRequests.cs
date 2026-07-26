using System.ComponentModel.DataAnnotations;

namespace CibersTest.Dtos;

public class LoginRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class CreateUserRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string Password { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int EmployeeId { get; set; }

    [Required]
    public string Role { get; set; } = string.Empty;
}

public class CurrentUserResponse
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int? EmployeeId { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = [];
}

public class ResetPasswordRequest
{
    [Required]
    [MinLength(8)]
    public string Password { get; set; } = string.Empty;
}
