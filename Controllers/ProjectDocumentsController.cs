using CibersTest.Dtos;
using CibersTest.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CibersTest.Controllers;

[ApiController]
[Route("api/projects/{projectId:int}/documents")]
[Authorize]
public class ProjectDocumentsController : ControllerBase
{
    private readonly IProjectDocumentService _documentService;
    private readonly IAccessService _access;

    public ProjectDocumentsController(
        IProjectDocumentService documentService,
        IAccessService access
    )
    {
        _documentService = documentService;
        _access = access;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProjectDocumentResponse>>> GetAll(
        int projectId
    )
    {
        if (!await _access.CanViewProjectAsync(User, projectId))
        {
            return Forbid();
        }

        try
        {
            IReadOnlyList<ProjectDocumentResponse> documents =
                await _documentService.GetByProjectIdAsync(projectId);

            return Ok(documents);
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new
            {
                message = exception.Message
            });
        }
    }

    [HttpGet("{documentId:int}/download")]
    public async Task<IActionResult> Download(
        int projectId,
        int documentId
    )
    {
        if (!await _access.CanViewProjectAsync(User, projectId))
        {
            return Forbid();
        }

        try
        {
            ProjectDocumentFile document =
                await _documentService.DownloadAsync(
                    projectId,
                    documentId
                );

            return File(
                document.Content,
                document.ContentType,
                document.FileName
            );
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new
            {
                message = exception.Message
            });
        }
        catch (FileNotFoundException exception)
        {
            return NotFound(new
            {
                message = exception.Message
            });
        }
    }

    [HttpDelete("{documentId:int}")]
    public async Task<IActionResult> Delete(
        int projectId,
        int documentId
    )
    {
        if (!await _access.CanManageProjectAsync(User, projectId))
        {
            return Forbid();
        }

        bool deleted = await _documentService.DeleteAsync(
            projectId,
            documentId
        );

        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<ActionResult<ProjectDocumentResponse>> Upload(
        int projectId,
        [FromForm] IFormFile file
    )
    {
        if (!await _access.CanManageProjectAsync(User, projectId))
        {
            return Forbid();
        }

        try
        {
            await using Stream content = file.OpenReadStream();

            ProjectDocumentResponse document =
                await _documentService.UploadAsync(
                    projectId,
                    content,
                    file.FileName,
                    file.ContentType,
                    file.Length
                );

            return CreatedAtAction(
                nameof(GetAll),
                new { projectId },
                document
            );
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new
            {
                message = exception.Message
            });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new
            {
                message = exception.Message
            });
        }
    }
}
