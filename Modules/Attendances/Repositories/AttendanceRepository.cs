using BackEnd.Data;
using BackEnd.Modules.Attendances.Entities;
using BackEnd.Modules.Auth.Entities;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Modules.Attendances.Repositories;

// Interactúa con la base de datos
public class AttendanceRepository(AppDbContext db) {

  public Task<List<Attendance>> GetAllAsync(int? userId) {
    var query = db.Attendances
      .AsNoTracking()
      .Include(a => a.User)
      .AsQueryable();

    if (userId.HasValue)
      query = query.Where(a => a.UserId == userId.Value);

    return query
      .OrderByDescending(a => a.Date)
      .ThenByDescending(a => a.CheckIn)
      .ToListAsync();
  }

  public Task<Attendance?> GetByIdAsync(int id) =>
    db.Attendances
      .Include(a => a.User)
      .FirstOrDefaultAsync(a => a.Id == id);

  // Se usa para /today, check-in y check-out. Sin AsNoTracking: check-out necesita actualizar.
  public Task<Attendance?> GetByUserAndDateAsync(int userId, DateOnly date) =>
    db.Attendances
      .Include(a => a.User)
      .Where(a => a.UserId == userId && a.Date == date)
      .OrderBy(a => a.Id)
      .FirstOrDefaultAsync();

  public Task<User?> GetUserByUuidAsync(Guid uuid) =>
    db.Users
      .AsNoTracking()
      .FirstOrDefaultAsync(u => u.Uuid == uuid);

  public Task<bool> UserExistsAsync(int userId) =>
    db.Users.AnyAsync(u => u.Id == userId);

  public async Task<Attendance> AddAsync(Attendance attendance) {
    db.Attendances.Add(attendance);
    await db.SaveChangesAsync();
    return attendance;
  }

  public Task SaveChangesAsync() => db.SaveChangesAsync();

  public void Remove(Attendance attendance) => db.Attendances.Remove(attendance);
}
