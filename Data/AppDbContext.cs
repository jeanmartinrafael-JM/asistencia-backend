using BackEnd.Modules.Attendances.Entities;
using BackEnd.Modules.Auth.Entities;
using BackEnd.Modules.Departments.Entities;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options) {
  public DbSet<User> Users => Set<User>();
  public DbSet<Department> Departments => Set<Department>();
  public DbSet<Attendance> Attendances => Set<Attendance>();

  protected override void OnModelCreating(ModelBuilder modelBuilder) {
    modelBuilder.Entity<Department>(entity => {
      entity.Property(d => d.Name).HasMaxLength(100).IsRequired();
      entity.Property(d => d.Description).HasMaxLength(250);
      entity.HasIndex(d => d.Name).IsUnique();
    });

    modelBuilder.Entity<User>(entity => {
      entity.HasIndex(u => u.Email).IsUnique();
      entity.HasIndex(u => u.Uuid).IsUnique();
      entity.Property(u => u.Name).HasMaxLength(100);
      entity.Property(u => u.Email).HasMaxLength(150);
      entity.Property(u => u.Role).HasMaxLength(20);

      // Department 1─N User (al borrar el departamento, DepartmentId queda NULL)
      entity.HasOne(u => u.Department)
        .WithMany(d => d.Users)
        .HasForeignKey(u => u.DepartmentId)
        .OnDelete(DeleteBehavior.SetNull);
    });

    modelBuilder.Entity<Attendance>(entity => {
      entity.Property(a => a.Notes).HasMaxLength(250);
      entity.HasIndex(a => new { a.UserId, a.Date });

      // User 1─N Attendance (al borrar el usuario, se borran sus asistencias)
      entity.HasOne(a => a.User)
        .WithMany(u => u.Attendances)
        .HasForeignKey(a => a.UserId)
        .OnDelete(DeleteBehavior.Cascade);
    });
  }
}
