using System.ComponentModel.DataAnnotations;

namespace CibersTest.Dtos;

public class UpdateProjectRequest
{
    [Required(ErrorMessage = "Customer name is required")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;
    [Required(ErrorMessage = "Performer name is required")]
    [StringLength(100)]
    public string CustomerName { get; set; } = string.Empty;
    [Required(ErrorMessage = "Name is required")]
    [StringLength(100)]
    public string PerformerName { get; set; } = string.Empty;
    public int Priority { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    [Range(1, int.MaxValue)]
    public int ManagerId { get; set; }
}
