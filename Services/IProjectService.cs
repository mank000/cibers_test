using CibersTest.Dtos;

namespace CibersTest.Services;

public interface IProjectService
{
    Task<IReadOnlyList<ProjectResponse>> GetAllAsync(
        ProjectQueryParameters parameters,
        CurrentUserAccess? access = null
    );
    Task<ProjectResponse?> GetByIdAsync(int id);
    Task<ProjectResponse> CreateAsync(CreateProjectRequest request);
    Task<ProjectResponse?> UpdateAsync(
        int id,
        UpdateProjectRequest request
    );
    Task<bool> DeleteAsync(int id);

    Task AddEmployeeAsync(int projectId, int employeeId);
    Task<bool> RemoveEmployeeAsync(int projectId, int employeeId);
    Task<IReadOnlyList<EmployeeResponse>> GetEmployeesAsync(int projectId);
}
