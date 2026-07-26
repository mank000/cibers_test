using CibersTest.Dtos;
using CibersTest.Models;

namespace CibersTest.Services;

public interface IProjectTaskService
{
    Task<IReadOnlyList<ProjectTaskResponse>> GetAllAsync(
        ProjectTaskQueryParameters parameters,
        CurrentUserAccess access
    );
    Task<ProjectTaskResponse?> GetByIdAsync(int id);
    Task<ProjectTaskResponse> CreateAsync(
        CreateProjectTaskRequest request,
        int authorId
    );
    Task<ProjectTaskResponse?> UpdateAsync(
        int id,
        UpdateProjectTaskRequest request
    );
    Task<ProjectTaskResponse?> UpdateStatusAsync(
        int id,
        ProjectTaskStatus status
    );
    Task<bool> DeleteAsync(int id);
}
