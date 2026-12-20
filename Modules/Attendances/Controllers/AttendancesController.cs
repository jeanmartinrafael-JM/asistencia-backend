using System.Security.Claims;
using BackEnd.Modules.Attendances.Dtos;
using BackEnd.Modules.Attendances.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackEnd.Modules.Attendances.Controllers;

[ApiController]
[Route("/api/v1/attendances")]
[Authorize]
public class AttendancesController(AttendanceService attendanceService) : ControllerBase {
  private readonly AttendanceService _attendanceService = attendanceService;

  [HttpGet]
  public async Task<IActionResult> GetAll([FromQuery] int? userId) {
    var context = await ResolveContextAsync();
    if (context is null)
      return Unauthorized(new { message = "Sesión inválida" });

    if (!context.IsAdmin && userId.HasValue && userId.Value != context.UserId)
      return StatusCode(StatusCodes.Status403Forbidden,
        new { message = "No puedes consultar las asistencias de otro usuario" });

    return Ok(await _attendanceService.GetAllAsync(context, userId));
  }

  // Registro del día del usuario autenticado (Employee o Admin)
  [HttpGet("today")]
  public async Task<IActionResult> GetToday() {
    var context = await ResolveContextAsync();
    if (context is null)
      return Unauthorized(new { message = "Sesión inválida" });

    var attendance = await _attendanceService.GetTodayAsync(context);
    if (attendance is null)
      return NoContent();

    return Ok(attendance);
  }

  // Marca la entrada de hoy con la hora local del servidor
  [HttpPost("check-in")]
  public async Task<IActionResult> CheckIn() {
    var context = await ResolveContextAsync();
    if (context is null)
      return Unauthorized(new { message = "Sesión inválida" });

    var result = await _attendanceService.CheckInAsync(context);
    if (result.Status == CheckInStatus.AlreadyCheckedIn)
      return Conflict(new { message = "Ya marcaste tu entrada hoy" });

    return CreatedAtAction(nameof(GetToday), result.Attendance);
  }

  // Marca la salida de hoy con la hora local del servidor
  [HttpPost("check-out")]
  public async Task<IActionResult> CheckOut() {
    var context = await ResolveContextAsync();
    if (context is null)
      return Unauthorized(new { message = "Sesión inválida" });

    var result = await _attendanceService.CheckOutAsync(context);

    return result.Status switch {
      CheckOutStatus.NotFound => Conflict(new { message = "Primero debes marcar tu entrada" }),
      CheckOutStatus.AlreadyCheckedOut => Conflict(new { message = "Ya marcaste tu salida hoy" }),
      CheckOutStatus.InvalidRange => Conflict(
        new { message = "La hora de salida debe ser posterior a la hora de entrada" }),
      _ => Ok(result.Attendance)
    };
  }

  [HttpGet("{id:int}")]
  public async Task<IActionResult> GetById(int id) {
    var context = await ResolveContextAsync();
    if (context is null)
      return Unauthorized(new { message = "Sesión inválida" });

    var attendance = await _attendanceService.GetByIdAsync(id, context);
    if (attendance is null)
      return NotFound(new { message = "Asistencia no encontrada" });

    return Ok(attendance);
  }

  // CRUD manual: solo Admin (el Employee usa today / check-in / check-out)
  [Authorize(Roles = "Admin")]
  [HttpPost]
  public async Task<IActionResult> Create(AttendanceRequestDto dto) {
    var context = await ResolveContextAsync();
    if (context is null)
      return Unauthorized(new { message = "Sesión inválida" });

    var result = await _attendanceService.CreateAsync(dto, context);
    if (result.Status != AttendanceWriteStatus.Ok)
      return ToErrorResult(result.Status);

    return CreatedAtAction(
      nameof(GetById),
      new { id = result.Attendance!.Id },
      result.Attendance);
  }

  [Authorize(Roles = "Admin")]
  [HttpPut("{id:int}")]
  public async Task<IActionResult> Update(int id, AttendanceRequestDto dto) {
    var result = await _attendanceService.UpdateAsync(id, dto);
    if (result.Status != AttendanceWriteStatus.Ok)
      return ToErrorResult(result.Status);

    return Ok(result.Attendance);
  }

  [Authorize(Roles = "Admin")]
  [HttpDelete("{id:int}")]
  public async Task<IActionResult> Delete(int id) {
    var deleted = await _attendanceService.DeleteAsync(id);
    if (!deleted)
      return NotFound(new { message = "Asistencia no encontrada" });

    return NoContent();
  }

  // El claim NameIdentifier contiene el Uuid del usuario (ver TokenService)
  private async Task<AttendanceUserContext?> ResolveContextAsync() {
    var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!Guid.TryParse(value, out var uuid)) return null;

    return await _attendanceService.ResolveContextAsync(uuid, User.IsInRole("Admin"));
  }

  private IActionResult ToErrorResult(AttendanceWriteStatus status) => status switch {
    AttendanceWriteStatus.NotFound => NotFound(new { message = "Asistencia no encontrada" }),
    AttendanceWriteStatus.UserNotFound => BadRequest(new { message = "El usuario indicado no existe" }),
    _ => StatusCode(StatusCodes.Status500InternalServerError,
      new { message = "No se pudo procesar la solicitud" })
  };
}
