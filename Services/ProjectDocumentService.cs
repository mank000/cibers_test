using CibersTest.Data;
using CibersTest.Dtos;

using CibersTest.Models;
using Microsoft.EntityFrameworkCore;
namespace CibersTest.Services;


public class ProjectDocumentService : IProjectDocumentService
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<ProjectDocumentService> _logger;

    public ProjectDocumentService(
        AppDbContext db,
        IWebHostEnvironment environment,
        ILogger<ProjectDocumentService> logger
    )
    {
        _db = db;
        _environment = environment;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ProjectDocumentResponse>> GetByProjectIdAsync(int projectId)
    {
        Project? project = await _db.Projects.FindAsync(projectId);

        if (project is null)
        {
            throw new KeyNotFoundException("Project was not found.");
        }
        IQueryable<ProjectDocument> documents = _db.ProjectDocuments.AsNoTracking();
        return await documents
            .Where(document => document.ProjectId == projectId)
            .OrderBy(document => document.Id)
            .Select(document => new ProjectDocumentResponse
            {
                Id = document.Id,
                OriginalFileName = document.OriginalFileName,
                ContentType = document.ContentType,
                Size = document.Size,
                ProjectId = document.ProjectId
            })
            .ToListAsync();
    }

    public async Task<ProjectDocumentFile> DownloadAsync(
        int projectId,
        int documentId
    )
    {
        ProjectDocument? document = await _db.ProjectDocuments
            .AsNoTracking()
            .SingleOrDefaultAsync(document =>
                document.Id == documentId &&
                document.ProjectId == projectId
            );

        if (document is null)
        {
            throw new KeyNotFoundException("Document was not found.");
        }

        string fullPath = GetFullPath(document);

        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException(
                "The document file was not found on the server."
            );
        }

        FileStream content = new(
            fullPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            useAsync: true
        );

        return new ProjectDocumentFile
        {
            Content = content,
            ContentType = document.ContentType,
            FileName = document.OriginalFileName
        };
    }

    public async Task<bool> DeleteAsync(
        int projectId,
        int documentId
    )
    {
        ProjectDocument? document = await _db.ProjectDocuments
            .SingleOrDefaultAsync(document =>
                document.Id == documentId &&
                document.ProjectId == projectId
            );

        if (document is null)
        {
            return false;
        }

        string fullPath = GetFullPath(document);

        _db.ProjectDocuments.Remove(document);
        await _db.SaveChangesAsync();

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return true;
    }

    public void DeleteProjectFiles(int projectId)
    {
        string directoryPath = GetProjectDirectory(projectId);

        if (!Directory.Exists(directoryPath))
        {
            return;
        }

        try
        {
            Directory.Delete(directoryPath, recursive: true);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException
        )
        {
            _logger.LogError(
                exception,
                "Could not delete files for project {ProjectId}.",
                projectId
            );
        }
    }

    public async Task<ProjectDocumentResponse> UploadAsync(int projectId, Stream content, string originalFileName, string contentType, long size)
    {
        Project? project = await _db.Projects.FindAsync(projectId);

        if (project is null)
        {
            throw new KeyNotFoundException("Project was not found.");
        }

        const long maxFileSize = 10 * 1024 * 1024;

        if (size <= 0)
        {
            throw new ArgumentException("File is empty.");
        }

        if (size > maxFileSize)
        {
            throw new ArgumentException("File size cannot exceed 10 MB.");
        }
        string safeOriginalName = Path.GetFileName(originalFileName);

        if (string.IsNullOrWhiteSpace(safeOriginalName))
        {
            throw new ArgumentException("File name is invalid.");
        }

        if (safeOriginalName.Length > 100)
        {
            throw new ArgumentException(
                "File name cannot exceed 100 characters."
            );
        }
        string extension = Path
            .GetExtension(safeOriginalName)
            .ToLowerInvariant();

        string[] allowedExtensions =
        [
            ".pdf", ".doc", ".docx",
            ".xls", ".xlsx", ".txt",
            ".png", ".jpg", ".jpeg"
        ];

        if (!allowedExtensions.Contains(extension))
        {
            throw new ArgumentException("This file type is not allowed.");
        }
        string storedFileName = $"{Guid.NewGuid():N}{extension}";

        string directoryPath = GetProjectDirectory(projectId);

        Directory.CreateDirectory(directoryPath);

        string fullPath = Path.Combine(
            directoryPath,
            storedFileName
        );


        try
        {
            await using (FileStream target = new(
                fullPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true
            ))
            {
                await content.CopyToAsync(target);
            }
            var document = new ProjectDocument
            {
                OriginalFileName = safeOriginalName,
                StoredFileName = storedFileName,
                ContentType = string.IsNullOrWhiteSpace(contentType)
        ? "application/octet-stream"
        : contentType,
                Size = size,
                ProjectId = projectId,
                Project = project
            };

            _db.ProjectDocuments.Add(document);
            await _db.SaveChangesAsync();

            return new ProjectDocumentResponse
            {
                Id = document.Id,
                OriginalFileName = document.OriginalFileName,
                ContentType = document.ContentType,
                Size = document.Size,
                ProjectId = document.ProjectId
            };

        }
        catch
        {
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }

            throw;
        }

    }

    private string GetFullPath(ProjectDocument document)
    {
        return Path.Combine(
            GetProjectDirectory(document.ProjectId),
            document.StoredFileName
        );
    }

    private string GetProjectDirectory(int projectId)
    {
        return Path.Combine(
            _environment.ContentRootPath,
            "uploads",
            "projects",
            projectId.ToString()
        );
    }
}
