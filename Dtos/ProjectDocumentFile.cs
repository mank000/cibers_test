namespace CibersTest.Dtos;

public class ProjectDocumentFile
{
    public required Stream Content { get; set; }
    public required string ContentType { get; set; }
    public required string FileName { get; set; }
}
