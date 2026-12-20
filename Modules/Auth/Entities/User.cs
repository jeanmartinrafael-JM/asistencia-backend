using BackEnd.Modules.Attendances.Entities;
using BackEnd.Modules.Departments.Entities;

namespace BackEnd.Modules.Auth.Entities;

public class User {
  public int Id { get; set; }
  public Guid Uuid { get; set; } = Guid.NewGuid();
  public required string Name { get; set; }
  public required string Email { get; set; }
  public required string PasswordHash { get; set; }
  public string Role { get; set; } = "Employee"; // Admin | Employee
  public bool IsActive { get; set; } = true;

  // Relación N─1: un usuario pertenece (opcionalmente) a un departamento
  public int? DepartmentId { get; set; }
  public Department? Department { get; set; }

  // Relación 1─N: un usuario tiene muchas asistencias
  public ICollection<Attendance> Attendances { get; set; } = [];
}
