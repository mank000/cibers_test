using CibersTest.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace CibersTest.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {

    }
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<ProjectEmployee> ProjectEmployees => Set<ProjectEmployee>();
    public DbSet<ProjectTask> Tasks => Set<ProjectTask>();
    public DbSet<ProjectDocument> ProjectDocuments =>
    Set<ProjectDocument>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<ProjectTask>(entity =>
        {
            entity.HasKey(task => task.Id);
            entity.Property(task => task.Name)
                .IsRequired()
                .HasMaxLength(100);
            entity.Property(task => task.Comment)
                .HasMaxLength(2000);
            entity.HasOne(task => task.Project)
                .WithMany(project => project.ProjectTasks)
                .HasForeignKey(task => task.ProjectId);
            entity.HasOne(task => task.Author)
                .WithMany()
                .HasForeignKey(task => task.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(task => task.Assignee)
                .WithMany()
                .HasForeignKey(task => task.AssigneeId)
                .OnDelete(DeleteBehavior.SetNull);
        });
        modelBuilder.Entity<Project>(entity =>
        {
            entity.HasKey(project => project.Id);

            entity
                .HasOne(project => project.Manager)
                .WithMany()
                .HasForeignKey(project => project.ManagerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.Property(project => project.Name)
                .IsRequired()
                .HasMaxLength(100);
            entity.Property(project => project.CustomerName)
                .IsRequired()
                .HasMaxLength(100);
            entity.Property(project => project.PerformerName)
                .IsRequired()
                .HasMaxLength(100);
        });
        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasKey(employee => employee.Id);
            entity.Property(employee => employee.Name)
                .IsRequired()
                .HasMaxLength(100);
            entity.HasIndex(employee => employee.Email)
                .IsUnique();
            entity.Property(employee => employee.Email)
                .IsRequired()
                .HasMaxLength(254);
            entity.Property(employee => employee.Surname)
                .IsRequired()
                .HasMaxLength(100);
            entity.Property(employee => employee.MiddleName).HasMaxLength(100);
        });
        modelBuilder.Entity<ProjectEmployee>(entity =>
        {
            entity
            .HasKey(projectEmployee => new
            {
                projectEmployee.ProjectId,
                projectEmployee.EmployeeId
            });
            entity
                .HasOne(projectEmployee => projectEmployee.Project)
                .WithMany(project => project.ProjectEmployees)
                .HasForeignKey(projectEmployee => projectEmployee.ProjectId);
            entity
                .HasOne(projectEmployee => projectEmployee.Employee)
                .WithMany(employee => employee.ProjectEmployees)
                .HasForeignKey(projectEmployee => projectEmployee.EmployeeId);
        });
        modelBuilder.Entity<ProjectDocument>(entity =>
        {
            entity
                .HasKey(document => document.Id);
            entity
                .HasOne(document => document.Project)
                .WithMany(project => project.Documents)
                .HasForeignKey(document => document.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Property(document => document.OriginalFileName)
                .IsRequired()
                .HasMaxLength(100);
            entity.Property(document => document.StoredFileName)
                .IsRequired()
                .HasMaxLength(100);
            entity.Property(document => document.ContentType)
                .IsRequired()
                .HasMaxLength(100);
        });
        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity
                .HasOne(user => user.Employee)
                .WithOne()
                .HasForeignKey<ApplicationUser>(user => user.EmployeeId)
                .OnDelete(DeleteBehavior.SetNull);

            entity
                .HasIndex(user => user.EmployeeId)
                .IsUnique();
        });
    }
}
