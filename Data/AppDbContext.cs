using BasicAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace BasicAPI.Data;

public class AppDbContext : DbContext
{
    // Constructor
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {

    }

    // Bảng Products trong database
    public DbSet<Product> Products { get; set; }

    // Bảng Categories trong database
    public DbSet<Category> Categories { get; set; }

    // Bảng Users trong database
    public DbSet<User> Users { get; set; }

    // Bảng RefreshTokens trong database
    public DbSet<RefreshToken> RefreshTokens { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(user => user.Username)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(user => user.FullName)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(user => user.Email)
                .HasMaxLength(256)
                .IsRequired();

            entity.HasIndex(user => user.Email)
                .IsUnique();

            entity.HasIndex(user => user.Username)
                .IsUnique();
        });

        modelBuilder.Entity<Product>()
            .HasIndex(x => new { x.Name, x.CategoryId })
            .IsUnique();

        modelBuilder.Entity<Product>()
            .HasOne(x => x.Category)
            .WithMany(x => x.Products)
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.Property(token => token.TokenHash)
                .HasMaxLength(128)
                .IsRequired();

            entity.Property(token => token.ReplacedByTokenHash)
                .HasMaxLength(128);

            entity.Ignore(token => token.IsExpired);
            entity.Ignore(token => token.IsRevoked);
            entity.Ignore(token => token.IsActive);

            entity.HasIndex(token => token.TokenHash)
                .IsUnique();

            entity.HasIndex(token => new { token.UserId, token.ExpiresAt });

            entity.HasOne(token => token.User)
                .WithMany(user => user.RefreshTokens)
                .HasForeignKey(token => token.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}