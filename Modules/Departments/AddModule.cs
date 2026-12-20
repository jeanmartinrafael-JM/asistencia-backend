using BackEnd.Modules.Departments.Repositories;
using BackEnd.Modules.Departments.Services;

namespace BackEnd.Modules.Departments;

public static class AddModule {
  public static IServiceCollection AddDepartmentsModule(this IServiceCollection services) {

    services.AddScoped<DepartmentService>();
    services.AddScoped<DepartmentRepository>();

    return services;
  }
}
