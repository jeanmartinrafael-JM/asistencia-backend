using BackEnd.Modules.Auth.Entities;

namespace BackEnd.Modules.Departments.Entities;

public class Department {
  public int Id { get; set; }
  public required string Name { get; set; }
  public string? Description { get; set; }

  // Relación 1─N: un departamento tiene muchos usuarios
  public ICollection<User> Users { get; set; } = [];
}
