using CibersTest.Models;
using CibersTest.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CibersTest.Data;

public static class IdentitySeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration
    )
    {
        RoleManager<IdentityRole> roleManager =
            services.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (string role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        string? email = configuration["SeedDirector:Email"];
        string? password = configuration["SeedDirector:Password"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        UserManager<ApplicationUser> userManager =
            services.GetRequiredService<UserManager<ApplicationUser>>();

        ApplicationUser? user = await userManager.FindByEmailAsync(email);

        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email.Trim().ToLowerInvariant(),
                Email = email.Trim().ToLowerInvariant(),
                EmailConfirmed = true
            };

            IdentityResult result = await userManager.CreateAsync(
                user,
                password
            );

            if (!result.Succeeded)
            {
                string errors = string.Join(
                    "; ",
                    result.Errors.Select(error => error.Description)
                );
                throw new InvalidOperationException(
                    $"Could not create seed director: {errors}"
                );
            }
        }

        if (!await userManager.IsInRoleAsync(user, AppRoles.Director))
        {
            await userManager.AddToRoleAsync(user, AppRoles.Director);
        }

        if (!user.EmployeeId.HasValue)
        {
            AppDbContext db =
                services.GetRequiredService<AppDbContext>();
            Employee? employee = await db.Employees.SingleOrDefaultAsync(
                employee => employee.Email == user.Email
            );

            if (employee is null)
            {
                employee = new Employee
                {
                    Name = "System",
                    Surname = "Director",
                    Email = user.Email!
                };
                db.Employees.Add(employee);
                await db.SaveChangesAsync();
            }

            user.EmployeeId = employee.Id;
            await userManager.UpdateAsync(user);
        }
    }
}
