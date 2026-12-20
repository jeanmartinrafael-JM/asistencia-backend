using System.Globalization;
using BackEnd.Modules.Attendances.Dtos;
using BackEnd.Modules.Attendances.Entities;
using BackEnd.Modules.Attendances.Repositories;
using Microsoft.Extensions.Options;

namespace BackEnd.Modules.Attendances.Services;

// Identidad del solicitante ya resuelta a Id interno + rol
public record AttendanceUserContext(int UserId, bool IsAdmin);

// POST/PUT/DELETE son solo para Admin: ya no existen estados de "prohibido"
public enum AttendanceWriteStatus { Ok, NotFound, UserNotFound }

public record AttendanceWriteResult(
  AttendanceWriteStatus Status,
  AttendanceResponseDto? Attendance = null);

public enum CheckInStatus { Ok, AlreadyCheckedIn }

public record CheckInResult(CheckInStatus Status, AttendanceResponseDto? Attendance = null);

public enum CheckOutStatus { Ok, NotFound, AlreadyCheckedOut, InvalidRange }

public record CheckOutResult(CheckOutStatus Status, AttendanceResponseDto? Attendance = null);

public class AttendanceService(
  AttendanceRepository repository,
  IOptions<AttendanceOptions> options) {

  private readonly TimeOnly _workStart = ParseWorkStart(options.Value.WorkStartTime);
  private readonly int _graceMinutes = Math.Max(0, options.Value.GraceMinutes);

  // El claim NameIdentifier trae el Uuid público; aquí se resuelve el Id interno
  public async Task<AttendanceUserContext?> ResolveContextAsync(Guid userUuid, bool isAdmin) {
    var user = await repository.GetUserByUuidAsync(userUuid);
    return user is null ? null : new AttendanceUserContext(user.Id, isAdmin);
  }

  public async Task<IReadOnlyList<AttendanceResponseDto>> GetAllAsync(
    AttendanceUserContext context,
    int? userId) {
    // Un Employee nunca puede ver registros de otro usuario
    var filter = context.IsAdmin ? userId : context.UserId;
    var attendances = await repository.GetAllAsync(filter);
    return attendances.Select(ToResponse).ToList();
  }

  // Devuelve null tanto si no existe como si no es del usuario (→ 404 sin filtrar existencia)
  public async Task<AttendanceResponseDto?> GetByIdAsync(
    int id,
    AttendanceUserContext context) {
    var attendance = await repository.GetByIdAsync(id);
    if (attendance is null) return null;
    if (!context.IsAdmin && attendance.UserId != context.UserId) return null;

    return ToResponse(attendance);
  }

  // Registro de hoy del usuario autenticado (null → 204)
  public async Task<AttendanceResponseDto?> GetTodayAsync(AttendanceUserContext context) {
    var attendance = await repository.GetByUserAndDateAsync(context.UserId, Today());

    return attendance is null ? null : ToResponse(attendance);
  }

  public async Task<CheckInResult> CheckInAsync(AttendanceUserContext context) {
    var now = DateTime.Now;
    var today = DateOnly.FromDateTime(now);

    if (await repository.GetByUserAndDateAsync(context.UserId, today) is not null)
      return new CheckInResult(CheckInStatus.AlreadyCheckedIn);

    var attendance = new Attendance {
      UserId = context.UserId,
      Date = today,
      CheckIn = CurrentTime(now),
      CheckOut = null
    };

    await repository.AddAsync(attendance);
    var created = await repository.GetByIdAsync(attendance.Id);

    return new CheckInResult(CheckInStatus.Ok, ToResponse(created!));
  }

  public async Task<CheckOutResult> CheckOutAsync(AttendanceUserContext context) {
    var now = DateTime.Now;
    var attendance = await repository.GetByUserAndDateAsync(context.UserId, DateOnly.FromDateTime(now));

    if (attendance is null)
      return new CheckOutResult(CheckOutStatus.NotFound);

    if (attendance.CheckOut is not null)
      return new CheckOutResult(CheckOutStatus.AlreadyCheckedOut);

    var checkOut = CurrentTime(now);
    if (checkOut <= attendance.CheckIn)
      return new CheckOutResult(CheckOutStatus.InvalidRange);

    attendance.CheckOut = checkOut;
    await repository.SaveChangesAsync();

    return new CheckOutResult(CheckOutStatus.Ok, ToResponse(attendance));
  }

  // Solo Admin: si no indica UserId, el registro queda a su nombre
  public async Task<AttendanceWriteResult> CreateAsync(
    AttendanceRequestDto dto,
    AttendanceUserContext context) {
    var targetUserId = dto.UserId ?? context.UserId;

    if (!await repository.UserExistsAsync(targetUserId))
      return new AttendanceWriteResult(AttendanceWriteStatus.UserNotFound);

    var attendance = new Attendance {
      UserId = targetUserId,
      Date = dto.Date!.Value,
      CheckIn = dto.CheckIn!.Value,
      CheckOut = dto.CheckOut,
      Notes = Normalize(dto.Notes)
    };

    await repository.AddAsync(attendance);
    var created = await repository.GetByIdAsync(attendance.Id);

    return new AttendanceWriteResult(AttendanceWriteStatus.Ok, ToResponse(created!));
  }

  // Solo Admin: puede editar cualquier registro y reasignarlo a otro usuario
  public async Task<AttendanceWriteResult> UpdateAsync(int id, AttendanceRequestDto dto) {
    var attendance = await repository.GetByIdAsync(id);
    if (attendance is null)
      return new AttendanceWriteResult(AttendanceWriteStatus.NotFound);

    var targetUserId = dto.UserId ?? attendance.UserId;

    if (targetUserId != attendance.UserId && !await repository.UserExistsAsync(targetUserId))
      return new AttendanceWriteResult(AttendanceWriteStatus.UserNotFound);

    attendance.UserId = targetUserId;
    attendance.Date = dto.Date!.Value;
    attendance.CheckIn = dto.CheckIn!.Value;
    attendance.CheckOut = dto.CheckOut;
    attendance.Notes = Normalize(dto.Notes);
    await repository.SaveChangesAsync();

    var updated = await repository.GetByIdAsync(id);
    return new AttendanceWriteResult(AttendanceWriteStatus.Ok, ToResponse(updated!));
  }

  // Solo Admin: devuelve false si el registro no existe (→ 404)
  public async Task<bool> DeleteAsync(int id) {
    var attendance = await repository.GetByIdAsync(id);
    if (attendance is null) return false;

    repository.Remove(attendance);
    await repository.SaveChangesAsync();
    return true;
  }

  private static DateOnly Today() => DateOnly.FromDateTime(DateTime.Now);

  // Hora local del servidor, sin fracciones de segundo (JSON y BD quedan en HH:mm:ss)
  private static TimeOnly CurrentTime(DateTime now) => new(now.Hour, now.Minute, now.Second);

  private static string? Normalize(string? value) =>
    string.IsNullOrWhiteSpace(value) ? null : value.Trim();

  private static TimeOnly ParseWorkStart(string? value) =>
    TimeOnly.TryParseExact(
      value,
      ["HH:mm", "HH:mm:ss"],
      CultureInfo.InvariantCulture,
      DateTimeStyles.None,
      out var parsed)
      ? parsed
      : new TimeOnly(8, 0);

  // Campos calculados de puntualidad: no se guardan en BD, se derivan al mapear
  private AttendanceResponseDto ToResponse(Attendance a) {
    var cutoff = _workStart.AddMinutes(_graceMinutes);
    var isLate = a.CheckIn > cutoff;
    var lateMinutes = isLate ? (int)(a.CheckIn - _workStart).TotalMinutes : 0;

    var lateText = !isLate
      ? "A tiempo"
      : lateMinutes < 60
        ? $"{lateMinutes} min tarde"
        : $"{lateMinutes / 60}h {lateMinutes % 60}min tarde";

    return new AttendanceResponseDto(
      a.Id,
      a.UserId,
      a.User.Uuid,
      a.User.Name,
      a.Date,
      a.CheckIn,
      a.CheckOut,
      a.Notes,
      isLate,
      lateMinutes,
      lateText);
  }
}
