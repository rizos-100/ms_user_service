using Microsoft.EntityFrameworkCore;
using UserService.Domain.Entities;

namespace UserService.Infrastructure.Persistence;

public class UserDbContext : DbContext
{
    public UserDbContext(DbContextOptions<UserDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<User>(entidad =>
        {
            entidad.ToTable("users");
            entidad.HasKey(u => u.Id);

            entidad.Property(u => u.Email).HasColumnName("email").HasMaxLength(254).IsRequired();
            entidad.HasIndex(u => u.Email).IsUnique();

            entidad.Property(u => u.FirstName).HasColumnName("first_name").HasMaxLength(100).IsRequired();
            entidad.Property(u => u.LastName).HasColumnName("last_name").HasMaxLength(100).IsRequired();

            entidad.Property(u => u.Status).HasColumnName("status").HasConversion<int>().IsRequired();
            entidad.Property(u => u.CreatedAt).HasColumnName("created_at").IsRequired();
            entidad.Property(u => u.UpdatedAt).HasColumnName("updated_at");

            entidad.HasIndex(u => u.Status);
        });
    }
}
