using System.ComponentModel.DataAnnotations;

namespace BackEnd.Modules.Departments.Dtos;

public class CreateDepartmentRequestDto {

  [Required(ErrorMessage = "El nombre es requerido")]
  [MaxLength(100, ErrorMessage = "El nombre no debe superar los 100 caracteres")]
  public required string Name { get; set; }

  [MaxLength(250, ErrorMessage = "La descripción no debe superar los 250 caracteres")]
  public string? Description { get; set; }
}

public class UpdateDepartmentRequestDto {

  [Required(ErrorMessage = "El nombre es requerido")]
  [MaxLength(100, ErrorMessage = "El nombre no debe superar los 100 caracteres")]
  public required string Name { get; set; }

  [MaxLength(250, ErrorMessage = "La descripción no debe superar los 250 caracteres")]
  public string? Description { get; set; }
}

public record DepartmentResponseDto(int Id, string Name, string? Description, int UserCount);
