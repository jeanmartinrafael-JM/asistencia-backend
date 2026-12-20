using System.ComponentModel.DataAnnotations;

namespace BackEnd.Modules.Attendances.Dtos;

public class AttendanceRequestDto : IValidatableObject {

  // Solo el Admin puede indicar el usuario destino; para un Employee se ignora
  // (si un Employee envía un UserId distinto al suyo, se responde 403).
  [Range(1, int.MaxValue, ErrorMessage = "El usuario indicado no es válido")]
  public int? UserId { get; set; }

  [Required(ErrorMessage = "La fecha es requerida")]
  public DateOnly? Date { get; set; }

  [Required(ErrorMessage = "La hora de entrada es requerida")]
  public TimeOnly? CheckIn { get; set; }

  public TimeOnly? CheckOut { get; set; }

  [MaxLength(250, ErrorMessage = "Las notas no deben superar los 250 caracteres")]
  public string? Notes { get; set; }

  public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) {
    if (CheckIn.HasValue && CheckOut.HasValue && CheckOut.Value <= CheckIn.Value)
      yield return new ValidationResult(
        "La hora de salida debe ser posterior a la hora de entrada",
        [nameof(CheckOut)]);
  }
}

public record AttendanceResponseDto(
  int Id,
  int UserId,
  Guid UserUuid,
  string UserName,
  DateOnly Date,
  TimeOnly CheckIn,
  TimeOnly? CheckOut,
  string? Notes,
  bool IsLate,
  int LateMinutes,
  string LateText);
