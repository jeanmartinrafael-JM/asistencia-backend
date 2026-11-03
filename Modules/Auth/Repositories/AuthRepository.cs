using BackEnd.Data;
using BackEnd.Modules.Auth.Entities;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Modules.Auth.Repositories;

// Interactúa con la base de datos
public class AuthRepository(AppDbContext db) {

  public Task<User?> GetByEmailAsync(string email) =>
    db.Users.FirstOrDefaultAsync(u => u.Email == email);

  public Task<bool> EmailExistsAsync(string email) =>
    db.Users.AnyAsync(u => u.Email == email);

  public async Task AddAsync(User user) {
    db.Users.Add(user);
    await db.SaveChangesAsync();
  }
}