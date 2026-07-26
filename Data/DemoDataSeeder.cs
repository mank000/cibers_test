using CibersTest.Models;
using CibersTest.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CibersTest.Data;

public static class DemoDataSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        AppDbContext db =
            services.GetRequiredService<AppDbContext>();
        UserManager<ApplicationUser> userManager =
            services.GetRequiredService<UserManager<ApplicationUser>>();

        Employee manager = await GetOrCreateEmployeeAsync(
            db,
            "Анна",
            "Волкова",
            "Сергеевна",
            "manager@cibers.local"
        );
        Employee developer = await GetOrCreateEmployeeAsync(
            db,
            "Максим",
            "Орлов",
            "Игоревич",
            "developer@cibers.local"
        );
        Employee analyst = await GetOrCreateEmployeeAsync(
            db,
            "Елена",
            "Соколова",
            "Андреевна",
            "analyst@cibers.local"
        );
        Employee designer = await GetOrCreateEmployeeAsync(
            db,
            "Мария",
            "Лебедева",
            null,
            "designer@cibers.local"
        );

        await GetOrCreateUserAsync(
            userManager,
            manager,
            "Manager123!",
            AppRoles.ProjectManager
        );
        await GetOrCreateUserAsync(
            userManager,
            developer,
            "Employee123!",
            AppRoles.Employee
        );

        Project portal = await GetOrCreateProjectAsync(
            db,
            "Корпоративный портал",
            "СеверТех",
            "CIBERS",
            new DateOnly(2026, 7, 1),
            new DateOnly(2026, 10, 30),
            5,
            manager
        );
        Project mobile = await GetOrCreateProjectAsync(
            db,
            "Мобильное приложение",
            "МедЛайн",
            "CIBERS",
            new DateOnly(2026, 8, 15),
            new DateOnly(2027, 1, 20),
            4,
            manager
        );
        Project analytics = await GetOrCreateProjectAsync(
            db,
            "Платформа аналитики",
            "Вектор",
            "CIBERS",
            new DateOnly(2026, 6, 10),
            new DateOnly(2026, 12, 15),
            3,
            manager
        );

        await AddMembersAsync(
            db,
            portal,
            manager,
            developer,
            analyst,
            designer
        );
        await AddMembersAsync(db, mobile, manager, developer, designer);
        await AddMembersAsync(db, analytics, manager, developer, analyst);

        await AddTaskAsync(
            db,
            portal,
            manager,
            developer,
            "Настроить авторизацию",
            "Подключить Identity и ролевую модель.",
            5,
            ProjectTaskStatus.Done
        );
        await AddTaskAsync(
            db,
            portal,
            manager,
            designer,
            "Подготовить дизайн главной страницы",
            "Согласовать адаптивные состояния.",
            3,
            ProjectTaskStatus.InProgress
        );
        await AddTaskAsync(
            db,
            mobile,
            manager,
            developer,
            "Реализовать API уведомлений",
            "Добавить получение и подтверждение уведомлений.",
            4,
            ProjectTaskStatus.ToDo
        );
        await AddTaskAsync(
            db,
            mobile,
            manager,
            designer,
            "Собрать UI-kit",
            "Кнопки, поля, карточки и состояния ошибок.",
            2,
            ProjectTaskStatus.InProgress
        );
        await AddTaskAsync(
            db,
            analytics,
            manager,
            analyst,
            "Описать метрики отчёта",
            "Подготовить список показателей для первого релиза.",
            3,
            ProjectTaskStatus.Done
        );
        await AddTaskAsync(
            db,
            analytics,
            manager,
            developer,
            "Добавить экспорт CSV",
            null,
            2,
            ProjectTaskStatus.ToDo
        );
    }

    private static async Task<Employee> GetOrCreateEmployeeAsync(
        AppDbContext db,
        string name,
        string surname,
        string? middleName,
        string email
    )
    {
        Employee? employee = await db.Employees.SingleOrDefaultAsync(
            item => item.Email == email
        );

        if (employee is not null)
        {
            return employee;
        }

        employee = new Employee
        {
            Name = name,
            Surname = surname,
            MiddleName = middleName,
            Email = email
        };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        return employee;
    }

    private static async Task GetOrCreateUserAsync(
        UserManager<ApplicationUser> userManager,
        Employee employee,
        string password,
        string role
    )
    {
        ApplicationUser? user =
            await userManager.FindByEmailAsync(employee.Email);

        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = employee.Email,
                Email = employee.Email,
                EmailConfirmed = true,
                EmployeeId = employee.Id
            };
            IdentityResult result =
                await userManager.CreateAsync(user, password);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join(
                        "; ",
                        result.Errors.Select(error => error.Description)
                    )
                );
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }
    }

    private static async Task<Project> GetOrCreateProjectAsync(
        AppDbContext db,
        string name,
        string customer,
        string performer,
        DateOnly startDate,
        DateOnly endDate,
        int priority,
        Employee manager
    )
    {
        Project? project = await db.Projects.SingleOrDefaultAsync(
            item => item.Name == name
        );

        if (project is not null)
        {
            return project;
        }

        project = new Project
        {
            Name = name,
            CustomerName = customer,
            PerformerName = performer,
            StartDate = startDate,
            EndDate = endDate,
            Priority = priority,
            ManagerId = manager.Id,
            Manager = manager
        };
        db.Projects.Add(project);
        await db.SaveChangesAsync();
        return project;
    }

    private static async Task AddMembersAsync(
        AppDbContext db,
        Project project,
        params Employee[] employees
    )
    {
        foreach (Employee employee in employees)
        {
            bool exists = await db.ProjectEmployees.AnyAsync(item =>
                item.ProjectId == project.Id &&
                item.EmployeeId == employee.Id
            );

            if (!exists)
            {
                db.ProjectEmployees.Add(new ProjectEmployee
                {
                    ProjectId = project.Id,
                    EmployeeId = employee.Id,
                    Project = project,
                    Employee = employee
                });
            }
        }

        await db.SaveChangesAsync();
    }

    private static async Task AddTaskAsync(
        AppDbContext db,
        Project project,
        Employee author,
        Employee assignee,
        string name,
        string? comment,
        int priority,
        ProjectTaskStatus status
    )
    {
        bool exists = await db.Tasks.AnyAsync(item =>
            item.ProjectId == project.Id && item.Name == name
        );

        if (exists)
        {
            return;
        }

        db.Tasks.Add(new ProjectTask
        {
            Name = name,
            Comment = comment,
            Priority = priority,
            Status = status,
            ProjectId = project.Id,
            Project = project,
            AuthorId = author.Id,
            Author = author,
            AssigneeId = assignee.Id,
            Assignee = assignee
        });
        await db.SaveChangesAsync();
    }
}
