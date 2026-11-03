using System.Security.Claims;
using BackEnd.Modules.Auth.Dtos;
using BackEnd.Modules.Auth.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackEnd.Modules.Auth.Controllers;

[ApiController]
[Route("/api/v1/[controller]")]
public class AuthController(AuthService authService) : ControllerBase {
  private readonly AuthService _authService = authService;
  private const string CookieName = "access_token";

  [HttpPost("login")]
  public async Task<IActionResult> Login(LoginRequestDto loginRequestDto) {
    var result = await _authService.LoginAsync(loginRequestDto);

    if (result is null)
      return Unauthorized(new { message = "Credenciales inválidas" });

    Response.Cookies.Append(CookieName, result.Token, new CookieOptions {
      HttpOnly = true,
      Secure = true,
      SameSite = SameSiteMode.Lax,
      Expires = DateTimeOffset.UtcNow.AddHours(2)
    });

    return Ok(result.User);
  }

  [HttpPost("register")]
  public async Task<IActionResult> Register(RegisterRequestDto registerRequestDto) {
    var user = await _authService.RegisterAsync(registerRequestDto);

    if (user is null)
      return Conflict(new { message = "El correo ya está registrado" });

    return Created(string.Empty, user);
  }

  [HttpPost("logout")]
  public IActionResult Logout() {
    Response.Cookies.Delete(CookieName, new CookieOptions {
      HttpOnly = true,
      Secure = true,
      SameSite = SameSiteMode.Lax
    });
    return NoContent();
  }

  [Authorize]
  [HttpGet("me")]
  public IActionResult Me() {
    return Ok(new {
      Uuid = User.FindFirstValue(ClaimTypes.NameIdentifier),
      Name = User.FindFirstValue(ClaimTypes.Name),
      Email = User.FindFirstValue(ClaimTypes.Email),
      Role = User.FindFirstValue(ClaimTypes.Role)
    });
  }
}