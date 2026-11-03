using System.Text;
using BackEnd.Data;
using BackEnd.Modules.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// CORS: AllowCredentials es obligatorio para que el navegador envíe la cookie
builder.Services.AddCors(options => {
  options.AddPolicy("FrontEnd", (policy) => {
    policy
    .WithOrigins("http://localhost:5173")
    .AllowAnyMethod()
    .AllowAnyHeader()
    .AllowCredentials();
  });
});

builder.Services.AddControllers();
builder.Services.AddAuthModule();

builder.Services.AddDbContext<AppDbContext>((option) => {
  option.UseNpgsql(builder.Configuration.GetConnectionString("postgresConnection"));
});

// Autenticación JWT leyendo el token desde la cookie HttpOnly
var jwtKey = builder.Configuration["Jwt:Key"]
  ?? throw new InvalidOperationException("Falta Jwt:Key en los user-secrets.");

builder.Services
  .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
  .AddJwtBearer(options => {
    options.TokenValidationParameters = new TokenValidationParameters {
      ValidateIssuer = false,
      ValidateAudience = false,
      ValidateLifetime = true,
      ValidateIssuerSigningKey = true,
      IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
      ClockSkew = TimeSpan.Zero
    };

    options.Events = new JwtBearerEvents {
      OnMessageReceived = context => {
        context.Token = context.Request.Cookies["access_token"];
        return Task.CompletedTask;
      }
    };
  });
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseCors("FrontEnd");
app.UseAuthentication();   // primero: ¿quién eres?
app.UseAuthorization();    // después: ¿puedes entrar?
app.MapControllers();
app.Run();