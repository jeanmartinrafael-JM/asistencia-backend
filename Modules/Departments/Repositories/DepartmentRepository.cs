using BackEnd.Data;
using BackEnd.Modules.Departments.Entities;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Modules.Departments.Repositories;

// Interactúa con la base de datos
public class DepartmentRepository(AppDbContext db) {

  public Task<List<Department>> GetAllAsync() =>
    db.Departments
      .AsNoTracking()
      .Include(d => d.Users)
      .OrderBy(d => d.Name)
      .ToListAsync();

  public Task<Department?> GetByIdAsync(int id) =>
    db.Departments
      .Include(d => d.Users)
      .FirstOrDefaultAsync(d => d.Id == id);

  public Task<bool> NameExistsAsync(string name, int? excludeId = null) {
    var normalized = name.ToLower();
    return db.Departments.AnyAsync(d =>
      d.Name.ToLower() == normalized && (excludeId == null || d.Id != excludeId));
  }

  public async Task<Department> AddAsync(Department department) {
    db.Departments.Add(department);
    await db.SaveChangesAsync();
    return department;
  }

  public Task SaveChangesAsync() => db.SaveChangesAsync();

  public void Remove(Department department) => db.Departments.Remove(department);
}
