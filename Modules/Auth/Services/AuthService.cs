using BackEnd.Modules.Auth.Dtos;
using BackEnd.Modules.Auth.Entities;
using BackEnd.Modules.Auth.Repositories;

namespace BackEnd.Modules.Auth.Services;

public enum LoginStatus { Ok, InvalidCredentials, Inactive }

public record LoginResult(
  LoginStatus Status,
  UserResponseDto? User = null,
  string? Token = null);

public enum RegisterStatus { Ok, EmailTaken, DepartmentNotFound }

public record RegisterResult(RegisterStatus Status, UserResponseDto? User = null);

public enum UserWriteStatus { Ok, NotFound, DepartmentNotFound, LastAdmin }

public record UserWriteResult(UserWriteStatus Status, UserListItemDto? User = null);

public enum UserDeleteStatus { Ok, NotFound, Self, LastAdmin }

public class AuthService(AuthRepository repository, TokenService tokenService) {

  public async Task<LoginResult> LoginAsync(LoginRequestDto dto) {
    var email = dto.Email.Trim().ToLowerInvariant();
    var user = await repository.GetByEmailAsync(email);

    if (user is null) return new LoginResult(LoginStatus.InvalidCredentials);
    if (!user.IsActive) return new LoginResult(LoginStatus.Inactive);
    if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
      return new LoginResult(LoginStatus.InvalidCredentials);

    return new LoginResult(LoginStatus.Ok, ToResponse(user), tokenService.Generate(user));
  }

  public async Task<RegisterResult> RegisterAsync(RegisterRequestDto dto) {
    var email = dto.Email.Trim().ToLowerInvariant();

    if (await repository.EmailExistsAsync(email))
      return new RegisterResult(RegisterStatus.EmailTaken);

    if (dto.DepartmentId.HasValue && !await repository.DepartmentExistsAsync(dto.DepartmentId.Value))
      return new RegisterResult(RegisterStatus.DepartmentNotFound);

    var user = new User {
      Name = dto.Name.Trim(),
      Email = email,
      PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
      Role = dto.Role,
      DepartmentId = dto.DepartmentId
    };

    await repository.AddAsync(user);

    // Se recarga con Include(Department) para devolver DepartmentName
    var created = await repository.GetByEmailAsync(email);
    return new RegisterResult(RegisterStatus.Ok, ToResponse(created!));
  }

  public async Task<UserResponseDto?> GetByUuidAsync(Guid uuid) {
    var user = await repository.GetByUuidAsync(uuid);
    return user is null ? null : ToResponse(user);
  }

  public async Task<IReadOnlyList<UserListItemDto>> GetUsersAsync() {
    var users = await repository.GetAllAsync();
    return users.Select(ToListItem).ToList();
  }

  public async Task<UserListItemDto?> GetUserByIdAsync(int id) {
    var user = await repository.GetByIdReadOnlyAsync(id);
    return user is null ? null : ToListItem(user);
  }

  public async Task<UserWriteResult> UpdateUserAsync(int id, UpdateUserRequestDto dto) {
    var user = await repository.GetByIdAsync(id);
    if (user is null)
      return new UserWriteResult(UserWriteStatus.NotFound);

    if (dto.DepartmentId.HasValue && !await repository.DepartmentExistsAsync(dto.DepartmentId.Value))
      return new UserWriteResult(UserWriteStatus.DepartmentNotFound);

    // Proteger al último administrador activo: no se le puede quitar el rol ni desactivar
    var removesAdminRole = dto.Role != "Admin";
    var deactivates = !dto.IsActive;
    if (user.Role == "Admin" && user.IsActive && (removesAdminRole || deactivates)) {
      var otherActiveAdmins = await repository.CountActiveAdminsAsync(id);
      if (otherActiveAdmins == 0)
        return new UserWriteResult(UserWriteStatus.LastAdmin);
    }

    user.Name = dto.Name.Trim();
    user.Role = dto.Role;
    user.DepartmentId = dto.DepartmentId;
    user.IsActive = dto.IsActive;
    if (!string.IsNullOrEmpty(dto.Password))
      user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

    // El email no se modifica
    await repository.SaveChangesAsync();

    var updated = await repository.GetByIdReadOnlyAsync(id);
    return new UserWriteResult(UserWriteStatus.Ok, ToListItem(updated!));
  }

  public async Task<UserDeleteStatus> DeleteUserAsync(int id, Guid currentUserUuid) {
    var user = await repository.GetByIdAsync(id);
    if (user is null) return UserDeleteStatus.NotFound;

    if (user.Uuid == currentUserUuid) return UserDeleteStatus.Self;

    if (user.Role == "Admin" && await repository.CountActiveAdminsAsync(id) == 0)
      return UserDeleteStatus.LastAdmin;

    // Las asistencias del usuario se eliminan por cascade en la BD
    repository.Remove(user);
    await repository.SaveChangesAsync();

    return UserDeleteStatus.Ok;
  }

  private static UserListItemDto ToListItem(User u) =>
    new(u.Id, u.Uuid, u.Name, u.Email, u.Role, u.IsActive, u.DepartmentId, u.Department?.Name);

  private static UserResponseDto ToResponse(User u) =>
    new(u.Uuid, u.Name, u.Email, u.Role, u.DepartmentId, u.Department?.Name);
}
