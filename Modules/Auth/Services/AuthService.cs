using BackEnd.Modules.Auth.Dtos;
using BackEnd.Modules.Auth.Entities;
using BackEnd.Modules.Auth.Repositories;

namespace BackEnd.Modules.Auth.Services;

public class AuthService(AuthRepository repository, TokenService tokenService) {

  public async Task<LoginResult?> LoginAsync(LoginRequestDto dto) {
    var email = dto.Email.Trim().ToLowerInvariant();
    var user = await repository.GetByEmailAsync(email);

    // Mismo resultado (null) para "no existe", "inactivo" y "contraseña mala"
    if (user is null || !user.IsActive) return null;
    if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash)) return null;

    return new LoginResult(ToResponse(user), tokenService.Generate(user));
  }

  public async Task<UserResponseDto?> RegisterAsync(RegisterRequestDto dto) {
    var email = dto.Email.Trim().ToLowerInvariant();

    if (await repository.EmailExistsAsync(email)) return null;

    var user = new User {
      Name = dto.Name.Trim(),
      Email = email,
      PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password)
    };

    await repository.AddAsync(user);
    return ToResponse(user);
  }

  private static UserResponseDto ToResponse(User u) => new(u.Uuid, u.Name, u.Email, u.Role);
}