using BackEnd.Data;
using BackEnd.Modules.Auth.Entities;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Modules.Auth.Repositories;

// Interactúa con la base de datos
public class AuthRepository(AppDbContext db) {

  public Task<User?> GetByEmailAsync(string email) =>
    db.Users
      .Include(u => u.Department)
      .FirstOrDefaultAsync(u => u.Email == email);

  public Task<User?> GetByUuidAsync(Guid uuid) =>
    db.Users
      .AsNoTracking()
      .Include(u => u.Department)
      .FirstOrDefaultAsync(u => u.Uuid == uuid);

  public Task<User?> GetByIdAsync(int id) =>
    db.Users
      .Include(u => u.Department)
      .FirstOrDefaultAsync(u => u.Id == id);

  public Task<User?> GetByIdReadOnlyAsync(int id) =>
    db.Users
      .AsNoTracking()
      .Include(u => u.Department)
      .FirstOrDefaultAsync(u => u.Id == id);

  public Task<List<User>> GetAllAsync() =>
    db.Users
      .AsNoTracking()
      .Include(u => u.Department)
      .OrderBy(u => u.Name)
      .ToListAsync();

  public Task<bool> EmailExistsAsync(string email) =>
    db.Users.AnyAsync(u => u.Email == email);

  public Task<bool> DepartmentExistsAsync(int departmentId) =>
    db.Departments.AnyAsync(d => d.Id == departmentId);

  // Admin activo distinto al usuario indicado (para proteger al último administrador)
  public Task<int> CountActiveAdminsAsync(int excludeId) =>
    db.Users.CountAsync(u => u.Role == "Admin" && u.IsActive && u.Id != excludeId);

  public async Task AddAsync(User user) {
    db.Users.Add(user);
    await db.SaveChangesAsync();
  }

  public Task SaveChangesAsync() => db.SaveChangesAsync();

  public void Remove(User user) => db.Users.Remove(user);
}
