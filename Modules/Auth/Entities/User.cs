namespace BackEnd.Modules.Auth.Entities;

public class User {
  public int Id { get; set; }
  public Guid Uuid { get; set; } = Guid.NewGuid();
  public required string Name { get; set; }
  public required string Email { get; set; }
  public required string PasswordHash { get; set; }
  public string Role { get; set; } = "Employee"; // Admin | Employee
  public bool IsActive { get; set; } = true;
}