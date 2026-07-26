using CibersTest.Data;
using CibersTest.Dtos;
using CibersTest.Models;
using Microsoft.EntityFrameworkCore;

namespace CibersTest.Services;

public class EmployeeService : IEmployeeService
{
    private readonly AppDbContext _db;

    public EmployeeService(AppDbContext db)
    {
        _db = db;
    }

    private static EmployeeResponse ToResponse(Employee employee)
    {
        return new EmployeeResponse
        {
            Id = employee.Id,
            Name = employee.Name,
            Surname = employee.Surname,
            MiddleName = employee.MiddleName,
            Email = employee.Email
        };
    }

    public async Task<EmployeeResponse> CreateAsync(CreateEmployeeRequest request)
    {
        string normalizedName = request.Name.Trim();
        string normalizedSurname = request.Surname.Trim();
        string? normalizedMiddleName = request.MiddleName?.Trim();
        string normalizedEmail = request.Email
            .Trim()
            .ToLowerInvariant();
        bool emailExists = await _db.Employees
            .IgnoreQueryFilters()
            .AnyAsync(employee => employee.Email == normalizedEmail);
        if (emailExists)
        {
            throw new InvalidOperationException(
                "An employee with this email already exists."
            );
        }
        var newEmployee = new Employee
        {
            Name = normalizedName,
            Surname = normalizedSurname,
            MiddleName = normalizedMiddleName,
            Email = normalizedEmail
        };
        await _db.AddAsync(newEmployee);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            throw new InvalidOperationException(
                "An employee with this email already exists.",
                exception
            );

        }
        return ToResponse(newEmployee);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        Employee? employee = await _db.Employees.FindAsync(id);
        if (employee is null)
        {
            return false;
        }

        _db.Employees.Remove(employee);
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException exception)
        {
            throw new InvalidOperationException(
            "The employee cannot be deleted because they are referenced by existing data.",
            exception
            );
        }
        return true;
    }

    public async Task<IReadOnlyList<EmployeeResponse>> GetAllAsync()
    {
        return await _db.Employees
            .AsNoTracking()
            .OrderBy(employee => employee.Id)
            .Select(employee => new EmployeeResponse
            {
                Id = employee.Id,
                Name = employee.Name,
                Surname = employee.Surname,
                MiddleName = employee.MiddleName,
                Email = employee.Email
            }).ToListAsync();
    }

    public async Task<EmployeeResponse?> GetByIdAsync(int id)
    {
        return await _db.Employees
            .AsNoTracking()
            .Select(employee => new EmployeeResponse
            {
                Id = employee.Id,
                Name = employee.Name,
                Surname = employee.Surname,
                MiddleName = employee.MiddleName,
                Email = employee.Email
            })
            .Where(employee => employee.Id == id)
            .SingleOrDefaultAsync();
    }

    public async Task<EmployeeResponse?> UpdateAsync(int id, UpdateEmployeeRequest request)
    {
        Employee? employee = await _db.Employees.FindAsync(id);
        if (employee is null)
        {
            return null;
        }
        string normalizedName = request.Name.Trim();
        string normalizedSurname = request.Surname.Trim();
        string? normalizedMiddleName = request.MiddleName?.Trim();
        string normalizedEmail = request.Email
            .Trim()
            .ToLowerInvariant();
        bool emailExists = await _db.Employees
            .IgnoreQueryFilters()
            .AnyAsync(employee => employee.Id != id && employee.Email == normalizedEmail);
        if (emailExists)
        {
            throw new InvalidOperationException(
                "An employee with this email already exists."
            );
        }
        employee.Name = normalizedName;
        employee.Surname = normalizedSurname;
        employee.MiddleName = normalizedMiddleName;
        employee.Email = normalizedEmail;
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            throw new InvalidOperationException(
                "An employee with this email already exists.",
                exception
            );

        }
        return ToResponse(employee);
    }
    public async Task<IReadOnlyList<EmployeeResponse>> SearchAsync(string? query, int limit)
    {
        IQueryable<Employee> employees = _db.Employees.AsNoTracking();
        int safeLimit = Math.Clamp(limit, 1, 50);
        if (!string.IsNullOrWhiteSpace(query))
        {
            string pattern = $"%{query.Trim()}%";

            employees = employees.Where(employee =>
                EF.Functions.Like(employee.Name, pattern) ||
                EF.Functions.Like(employee.Surname, pattern) ||
                EF.Functions.Like(employee.Email, pattern)
            );
        }
        return await employees.OrderBy(employees => employees.Surname)
        .ThenBy(employees => employees.Name)
        .Take(safeLimit)
        .Select(employee => new EmployeeResponse
        {
            Id = employee.Id,
            Name = employee.Name,
            Surname = employee.Surname,
            MiddleName = employee.MiddleName,
            Email = employee.Email
        })
        .ToListAsync();
    }
}