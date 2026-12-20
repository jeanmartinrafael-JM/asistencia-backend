using System.Text;
using BackEnd.Data;
using BackEnd.Modules.Attendances;
using BackEnd.Modules.Auth;
using BackEnd.Modules.Departments;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// CORS: orígenes permitidos desde configuración (Cors:Origins), default http://localhost:5173
var corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
  ?? ["http://localhost:5173"];

// AllowCredentials es obligatorio para que el navegador envíe la cookie
builder.Services.AddCors(options => {
  options.AddPolicy("FrontEnd", (policy) => {
    policy
    .WithOrigins(corsOrigins)
    .AllowAnyMethod()
    .AllowAnyHeader()
    .AllowCredentials();
  });
});

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddAuthModule();
builder.Services.AddDepartmentsModule();
builder.Services.AddAttendancesModule(builder.Configuration);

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

// Manejo global de excepciones: responde JSON { message } con 500 sin exponer la traza
app.UseExceptionHandler(errorApp => {
  errorApp.Run(async context => {
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    context.Response.ContentType = "application/json";
    await context.Response.WriteAsJsonAsync(new { message = "Ocurrió un error interno en el servidor." });
  });
});

app.UseHttpsRedirection();
app.UseCors("FrontEnd");
app.UseAuthentication();   // primero: ¿quién eres?
app.UseAuthorization();    // después: ¿puedes entrar?
app.MapControllers();

// Migra la base de datos y siembra los datos iniciales (idempotente)
await using (var scope = app.Services.CreateAsyncScope()) {
  var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
  await db.Database.MigrateAsync();
  await DbSeeder.SeedAsync(db);
}

app.Run();
