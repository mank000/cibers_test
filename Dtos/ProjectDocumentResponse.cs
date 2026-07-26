namespace CibersTest.Dtos;

public class ProjectDocumentResponse
{
    public int Id { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long Size { get; set; }
    public int ProjectId { get; set; }
}