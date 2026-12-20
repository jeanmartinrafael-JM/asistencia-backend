using BackEnd.Modules.Departments.Dtos;
using BackEnd.Modules.Departments.Entities;
using BackEnd.Modules.Departments.Repositories;

namespace BackEnd.Modules.Departments.Services;

public enum DepartmentWriteStatus { Ok, NotFound, NameTaken }

public record DepartmentWriteResult(DepartmentWriteStatus Status, DepartmentResponseDto? Department = null);

public class DepartmentService(DepartmentRepository repository) {

  public async Task<IReadOnlyList<DepartmentResponseDto>> GetAllAsync() {
    var departments = await repository.GetAllAsync();
    return departments.Select(ToResponse).ToList();
  }

  public async Task<DepartmentResponseDto?> GetByIdAsync(int id) {
    var department = await repository.GetByIdAsync(id);
    return department is null ? null : ToResponse(department);
  }

  public async Task<DepartmentWriteResult> CreateAsync(CreateDepartmentRequestDto dto) {
    var name = dto.Name.Trim();

    if (await repository.NameExistsAsync(name))
      return new DepartmentWriteResult(DepartmentWriteStatus.NameTaken);

    var department = await repository.AddAsync(new Department {
      Name = name,
      Description = Normalize(dto.Description)
    });

    return new DepartmentWriteResult(DepartmentWriteStatus.Ok, ToResponse(department));
  }

  public async Task<DepartmentWriteResult> UpdateAsync(int id, UpdateDepartmentRequestDto dto) {
    var department = await repository.GetByIdAsync(id);
    if (department is null)
      return new DepartmentWriteResult(DepartmentWriteStatus.NotFound);

    var name = dto.Name.Trim();
    if (await repository.NameExistsAsync(name, id))
      return new DepartmentWriteResult(DepartmentWriteStatus.NameTaken);

    department.Name = name;
    department.Description = Normalize(dto.Description);
    await repository.SaveChangesAsync();

    return new DepartmentWriteResult(DepartmentWriteStatus.Ok, ToResponse(department));
  }

  // Al eliminar, los usuarios del departamento quedan con DepartmentId = NULL (OnDelete SetNull)
  public async Task<bool> DeleteAsync(int id) {
    var department = await repository.GetByIdAsync(id);
    if (department is null) return false;

    repository.Remove(department);
    await repository.SaveChangesAsync();
    return true;
  }

  private static string? Normalize(string? value) =>
    string.IsNullOrWhiteSpace(value) ? null : value.Trim();

  private static DepartmentResponseDto ToResponse(Department d) =>
    new(d.Id, d.Name, d.Description, d.Users.Count);
}
