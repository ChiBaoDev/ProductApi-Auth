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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Product>()
            .HasIndex(x => new { x.Name, x.CategoryId })
            .IsUnique();

        modelBuilder.Entity<Product>()
            .HasOne(x => x.Category)
            .WithMany(x => x.Products)
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}