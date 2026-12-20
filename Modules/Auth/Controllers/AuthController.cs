using System.Security.Claims;
using BackEnd.Modules.Auth.Dtos;
using BackEnd.Modules.Auth.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackEnd.Modules.Auth.Controllers;

[ApiController]
[Route("/api/v1/[controller]")]
public class AuthController(AuthService authService, IWebHostEnvironment env) : ControllerBase {
  private readonly AuthService _authService = authService;
  private readonly IWebHostEnvironment _env = env;
  private const string CookieName = "access_token";

  // Secure solo fuera de Development: en dev el frontend corre en http y la cookie debe viajar
  private CookieOptions BuildCookieOptions(DateTimeOffset? expires = null) => new() {
    HttpOnly = true,
    Secure = !_env.IsDevelopment(),
    SameSite = SameSiteMode.Lax,
    Expires = expires
  };

  [HttpPost("login")]
  public async Task<IActionResult> Login(LoginRequestDto loginRequestDto) {
    var result = await _authService.LoginAsync(loginRequestDto);

    if (result.Status == LoginStatus.Inactive)
      return Unauthorized(new { message = "Cuenta desactivada" });

    if (result.Status != LoginStatus.Ok || result.User is null || result.Token is null)
      return Unauthorized(new { message = "Credenciales inválidas" });

    Response.Cookies.Append(
      CookieName,
      result.Token,
      BuildCookieOptions(DateTimeOffset.UtcNow.AddHours(2)));

    return Ok(result.User);
  }

  [Authorize(Roles = "Admin")]
  [HttpPost("register")]
  public async Task<IActionResult> Register(RegisterRequestDto registerRequestDto) {
    var result = await _authService.RegisterAsync(registerRequestDto);

    return result.Status switch {
      RegisterStatus.EmailTaken => Conflict(new { message = "El correo ya está registrado" }),
      RegisterStatus.DepartmentNotFound => BadRequest(new { message = "El departamento indicado no existe" }),
      _ => Created(string.Empty, result.User)
    };
  }

  [Authorize(Roles = "Admin")]
  [HttpGet("users")]
  public async Task<IActionResult> GetUsers() =>
    Ok(await _authService.GetUsersAsync());

  [Authorize(Roles = "Admin")]
  [HttpGet("users/{id:int}")]
  public async Task<IActionResult> GetUser(int id) {
    var user = await _authService.GetUserByIdAsync(id);
    if (user is null)
      return NotFound(new { message = "Usuario no encontrado" });

    return Ok(user);
  }

  [Authorize(Roles = "Admin")]
  [HttpPut("users/{id:int}")]
  public async Task<IActionResult> UpdateUser(int id, UpdateUserRequestDto dto) {
    var result = await _authService.UpdateUserAsync(id, dto);

    return result.Status switch {
      UserWriteStatus.NotFound => NotFound(new { message = "Usuario no encontrado" }),
      UserWriteStatus.DepartmentNotFound => BadRequest(new { message = "El departamento indicado no existe" }),
      UserWriteStatus.LastAdmin => Conflict(
        new { message = "No se puede quitar el rol Admin ni desactivar al último administrador activo" }),
      _ => Ok(result.User)
    };
  }

  [Authorize(Roles = "Admin")]
  [HttpDelete("users/{id:int}")]
  public async Task<IActionResult> DeleteUser(int id) {
    var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!Guid.TryParse(value, out var currentUserUuid))
      return Unauthorized(new { message = "Sesión inválida" });

    var status = await _authService.DeleteUserAsync(id, currentUserUuid);

    return status switch {
      UserDeleteStatus.NotFound => NotFound(new { message = "Usuario no encontrado" }),
      UserDeleteStatus.Self => Conflict(new { message = "No puedes eliminar tu propia cuenta" }),
      UserDeleteStatus.LastAdmin => Conflict(new { message = "No se puede eliminar al último administrador" }),
      _ => NoContent()
    };
  }

  [HttpPost("logout")]
  public IActionResult Logout() {
    Response.Cookies.Delete(CookieName, BuildCookieOptions());
    return NoContent();
  }

  [Authorize]
  [HttpGet("me")]
  public async Task<IActionResult> Me() {
    var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!Guid.TryParse(value, out var uuid))
      return Unauthorized(new { message = "Sesión inválida" });

    var user = await _authService.GetByUuidAsync(uuid);
    if (user is null)
      return Unauthorized(new { message = "Usuario no encontrado" });

    return Ok(user);
  }
}
