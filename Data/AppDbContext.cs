using Microsoft.EntityFrameworkCore;
using DocVaultApi.Models;

namespace DocVaultApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<FileRecord> Files => Set<FileRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Unique email
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // Category -> User (optional FK)
        modelBuilder.Entity<Category>()
            .HasOne(c => c.User)
            .WithMany(u => u.Categories)
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // FileRecord -> Category
        modelBuilder.Entity<FileRecord>()
            .HasOne(f => f.Category)
            .WithMany(c => c.Files)
            .HasForeignKey(f => f.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // FileRecord -> User
        modelBuilder.Entity<FileRecord>()
            .HasOne(f => f.User)
            .WithMany(u => u.Files)
            .HasForeignKey(f => f.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Seed default categories
        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Pessoal", IsDefault = true },
            new Category { Id = 2, Name = "Trabalho", IsDefault = true },
            new Category { Id = 3, Name = "Finanças", IsDefault = true },
            new Category { Id = 4, Name = "Saúde", IsDefault = true },
            new Category { Id = 5, Name = "Educação", IsDefault = true },
            new Category { Id = 6, Name = "Outros", IsDefault = true }
        );
    }
}
