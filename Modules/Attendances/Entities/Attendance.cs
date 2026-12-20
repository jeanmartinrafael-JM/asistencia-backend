using BackEnd.Modules.Auth.Entities;

namespace BackEnd.Modules.Attendances.Entities;

public class Attendance {
  public int Id { get; set; }

  public int UserId { get; set; }
  public User User { get; set; } = null!;

  public DateOnly Date { get; set; }
  public TimeOnly CheckIn { get; set; }
  public TimeOnly? CheckOut { get; set; }
  public string? Notes { get; set; }
}
