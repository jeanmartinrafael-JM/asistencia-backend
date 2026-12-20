namespace BackEnd.Modules.Auth.Dtos;

public record UserResponseDto(
  Guid Uuid,
  string Name,
  string Email,
  string Role,
  int? DepartmentId,
  string? DepartmentName);

public record UserListItemDto(
  int Id,
  Guid Uuid,
  string Name,
  string Email,
  string Role,
  bool IsActive,
  int? DepartmentId,
  string? DepartmentName);
