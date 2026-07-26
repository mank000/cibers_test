namespace CibersTest.Models;

public class ProjectDocument
{
    public int Id { get; set; }
    public required string OriginalFileName { get; set; }
    public required string StoredFileName { get; set; }
    public required string ContentType { get; set; }
    public long Size { get; set; }
    public int ProjectId { get; set; }
    public required Project Project { get; set; }
}