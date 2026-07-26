namespace CibersTest.Dtos;

public class ProjectQueryParameters
{
    public DateOnly? StartDateFrom { get; set; }
    public DateOnly? StartDateTo { get; set; }
    public int? Priority { get; set; }
    public string SortBy { get; set; } = "id";
    public bool Descending { get; set; }
}