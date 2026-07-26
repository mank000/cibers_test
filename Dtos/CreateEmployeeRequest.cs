using System.ComponentModel.DataAnnotations;

namespace CibersTest.Dtos;

public class CreateEmployeeRequest
{
    [Required(ErrorMessage = "Name is required")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Surname is required")]
    [StringLength(100)]
    public string Surname { get; set; } = string.Empty;

    [StringLength(100)]
    public string? MiddleName { get; set; }

    [Required(ErrorMessage = "Email is required")]
    [StringLength(254)]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
}