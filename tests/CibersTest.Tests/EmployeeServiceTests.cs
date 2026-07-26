using CibersTest.Dtos;
using CibersTest.Services;

namespace CibersTest.Tests;

public class EmployeeServiceTests
{
    [Fact]
    public async Task CreateAsync_NormalizesInputAndSavesEmployee()
    {
        await using TestDatabase database =
            await TestDatabase.CreateAsync();
        var service = new EmployeeService(database.Context);

        EmployeeResponse result = await service.CreateAsync(
            new CreateEmployeeRequest
            {
                Name = "  Ivan ",
                Surname = " Petrov  ",
                MiddleName = " Ivanovich ",
                Email = "  IVAN@EXAMPLE.COM "
            }
        );

        Assert.Equal("Ivan", result.Name);
        Assert.Equal("Petrov", result.Surname);
        Assert.Equal("Ivanovich", result.MiddleName);
        Assert.Equal("ivan@example.com", result.Email);
        Assert.Single(database.Context.Employees);
    }

    [Fact]
    public async Task CreateAsync_WithExistingEmail_ThrowsConflict()
    {
        await using TestDatabase database =
            await TestDatabase.CreateAsync();
        var service = new EmployeeService(database.Context);
        var request = new CreateEmployeeRequest
        {
            Name = "Ivan",
            Surname = "Petrov",
            Email = "ivan@example.com"
        };

        await service.CreateAsync(request);
        InvalidOperationException exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CreateAsync(request)
            );

        Assert.Contains("already exists", exception.Message);
        Assert.Single(database.Context.Employees);
    }

    [Fact]
    public async Task SearchAsync_FindsEmployeeByPartialSurname()
    {
        await using TestDatabase database =
            await TestDatabase.CreateAsync();
        var service = new EmployeeService(database.Context);
        await service.CreateAsync(new CreateEmployeeRequest
        {
            Name = "Anna",
            Surname = "Volkova",
            Email = "anna@example.com"
        });
        await service.CreateAsync(new CreateEmployeeRequest
        {
            Name = "Maxim",
            Surname = "Orlov",
            Email = "maxim@example.com"
        });

        IReadOnlyList<EmployeeResponse> result =
            await service.SearchAsync("Volk", 20);

        EmployeeResponse employee = Assert.Single(result);
        Assert.Equal("Volkova", employee.Surname);
    }
}
