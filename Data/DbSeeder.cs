using BackEnd.Modules.Attendances.Entities;
using BackEnd.Modules.Auth.Entities;
using BackEnd.Modules.Departments.Entities;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Data;

// Datos iniciales idempotentes: si ya existen, no se duplican
public static class DbSeeder {

  public static async Task SeedAsync(AppDbContext db) {
    var tech = await db.Departments.FirstOrDefaultAsync(d => d.Name == "Tecnología");
    if (tech is null) {
      tech = new Department {
        Name = "Tecnología",
        Description = "Departamento de desarrollo y sistemas"
      };
      db.Departments.Add(tech);
    }

    if (!await db.Departments.AnyAsync(d => d.Name == "Recursos Humanos")) {
      db.Departments.Add(new Department {
        Name = "Recursos Humanos",
        Description = "Gestión de personal y asistencia"
      });
    }

    await db.SaveChangesAsync();

    if (!await db.Users.AnyAsync(u => u.Email == "admin@asistencia.com")) {
      db.Users.Add(new User {
        Name = "Administrador",
        Email = "admin@asistencia.com",
        PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin12345"),
        Role = "Admin",
        IsActive = true
      });
    }

    var employee = await db.Users.FirstOrDefaultAsync(u => u.Email == "empleado@asistencia.com");
    if (employee is null) {
      employee = new User {
        Name = "Empleado Demo",
        Email = "empleado@asistencia.com",
        PasswordHash = BCrypt.Net.BCrypt.HashPassword("Empleado12345"),
        Role = "Employee",
        IsActive = true,
        DepartmentId = tech.Id
      };
      db.Users.Add(employee);
    }

    await db.SaveChangesAsync();

    if (!await db.Attendances.AnyAsync(a => a.UserId == employee.Id)) {
      var today = DateOnly.FromDateTime(DateTime.UtcNow);

      db.Attendances.AddRange(
        new Attendance {
          UserId = employee.Id,
          Date = today.AddDays(-2),
          CheckIn = new TimeOnly(8, 0),
          CheckOut = new TimeOnly(17, 0),
          Notes = "Jornada completa"
        },
        new Attendance {
          UserId = employee.Id,
          Date = today.AddDays(-1),
          CheckIn = new TimeOnly(8, 15),
          CheckOut = new TimeOnly(16, 45),
          Notes = "Llegada con 15 minutos de retraso"
        },
        new Attendance {
          UserId = employee.Id,
          Date = today,
          CheckIn = new TimeOnly(8, 5),
          CheckOut = null,
          Notes = "Jornada en curso"
        });

      await db.SaveChangesAsync();
    }
  }
}
