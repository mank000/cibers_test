using CibersTest.Dtos;

namespace CibersTest.Services;

public interface IProjectDocumentService
{
    Task<ProjectDocumentResponse> UploadAsync(
    int projectId,
    Stream content,
    string originalFileName,
    string contentType,
    long size
);
    Task<IReadOnlyList<ProjectDocumentResponse>> GetByProjectIdAsync(
        int projectId
    );
    Task<ProjectDocumentFile> DownloadAsync(
        int projectId,
        int documentId
    );
    Task<bool> DeleteAsync(
        int projectId,
        int documentId
    );
    void DeleteProjectFiles(int projectId);
}
