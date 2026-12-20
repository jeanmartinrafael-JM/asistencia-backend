using System.ComponentModel.DataAnnotations;

namespace BackEnd.Modules.Auth.Dtos;

public class UpdateUserRequestDto {

  [Required(ErrorMessage = "El nombre es requerido")]
  [MinLength(3, ErrorMessage = "El nombre debe tener al menos 3 caracteres")]
  [MaxLength(100, ErrorMessage = "El nombre no debe superar los 100 caracteres")]
  public required string Name { get; set; }

  [Required(ErrorMessage = "El rol es requerido")]
  [RegularExpression("^(Admin|Employee)$", ErrorMessage = "El rol debe ser Admin o Employee")]
  public string Role { get; set; } = "Employee";

  [Range(1, int.MaxValue, ErrorMessage = "El departamento indicado no es válido")]
  public int? DepartmentId { get; set; }

  public bool IsActive { get; set; } = true;

  // Opcional: si se envía, se re-hashea; si se omite, no se toca la contraseña actual
  [MinLength(8, ErrorMessage = "La contraseña debe tener mínimo 8 caracteres")]
  public string? Password { get; set; }
}
