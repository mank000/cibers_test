using CibersTest.Dtos;

namespace CibersTest.Services;

public interface IEmployeeService
{
    Task<IReadOnlyList<EmployeeResponse>> GetAllAsync();
    Task<EmployeeResponse?> GetByIdAsync(int id);
    Task<EmployeeResponse> CreateAsync(CreateEmployeeRequest request);
    Task<EmployeeResponse?> UpdateAsync(
        int id,
        UpdateEmployeeRequest request
    );
    Task<bool> DeleteAsync(int id);
    Task<IReadOnlyList<EmployeeResponse>> SearchAsync(string? query, int limit);
}