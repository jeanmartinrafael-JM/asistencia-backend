using BackEnd.Modules.Attendances.Repositories;
using BackEnd.Modules.Attendances.Services;

namespace BackEnd.Modules.Attendances;

public static class AddModule {
  public static IServiceCollection AddAttendancesModule(
    this IServiceCollection services,
    IConfiguration configuration) {

    services.Configure<AttendanceOptions>(configuration.GetSection("Attendance"));

    services.AddScoped<AttendanceService>();
    services.AddScoped<AttendanceRepository>();

    return services;
  }
}
