using BackEnd.Modules.Auth.Entities;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options) {
  public DbSet<User> Users => Set<User>();

  protected override void OnModelCreating(ModelBuilder modelBuilder) {
    modelBuilder.Entity<User>(entity => {
      entity.HasIndex(u => u.Email).IsUnique();
      entity.HasIndex(u => u.Uuid).IsUnique();
      entity.Property(u => u.Name).HasMaxLength(100);
      entity.Property(u => u.Email).HasMaxLength(150);
      entity.Property(u => u.Role).HasMaxLength(20);
    });
  }
}