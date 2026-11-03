using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BackEnd.Modules.Auth.Entities;
using Microsoft.IdentityModel.Tokens;

namespace BackEnd.Modules.Auth.Services;

public class TokenService(IConfiguration config) {

  public string Generate(User user) {
    var claims = new[] {
      new Claim(ClaimTypes.NameIdentifier, user.Uuid.ToString()),
      new Claim(ClaimTypes.Name, user.Name),
      new Claim(ClaimTypes.Email, user.Email),
      new Claim(ClaimTypes.Role, user.Role)
    };

    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
    var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

    var token = new JwtSecurityToken(
      claims: claims,
      expires: DateTime.UtcNow.AddHours(2),
      signingCredentials: credentials);

    return new JwtSecurityTokenHandler().WriteToken(token);
  }
}