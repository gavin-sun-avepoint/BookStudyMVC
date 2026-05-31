using BookSystemMVC.Models;
using Microsoft.EntityFrameworkCore;

namespace BookSystemMVC.Data;

public class BookSystemContext : DbContext
{
    public BookSystemContext(DbContextOptions<BookSystemContext> options) : base(options)
    {
    }

    public DbSet<Admin> Admins => Set<Admin>();

    public DbSet<Student> Students => Set<Student>();

    public DbSet<Book> Books => Set<Book>();

    public DbSet<BorrowRecord> BorrowRecords => Set<BorrowRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Admin>(entity =>
        {
            entity.Property(x => x.UserName).HasMaxLength(50);
            entity.Property(x => x.FullName).HasMaxLength(80);
            entity.HasIndex(x => x.UserName).IsUnique();
        });

        modelBuilder.Entity<Student>(entity =>
        {
            entity.Property(x => x.StudentNumber).HasMaxLength(32);
            entity.Property(x => x.FullName).HasMaxLength(80);
            entity.Property(x => x.Email).HasMaxLength(120);
            entity.Property(x => x.Phone).HasMaxLength(32);
            entity.Property(x => x.Department).HasMaxLength(120);
            entity.HasIndex(x => x.StudentNumber).IsUnique();
        });

        modelBuilder.Entity<Book>(entity =>
        {
            entity.Property(x => x.Title).HasMaxLength(160);
            entity.Property(x => x.Isbn).HasMaxLength(32);
            entity.Property(x => x.Author).HasMaxLength(80);
            entity.Property(x => x.Category).HasMaxLength(80);
            entity.Property(x => x.Publisher).HasMaxLength(120);
            entity.HasIndex(x => x.Isbn).IsUnique();
        });

        modelBuilder.Entity<BorrowRecord>(entity =>
        {
            entity.Property(x => x.Notes).HasMaxLength(240);

            entity.HasOne(x => x.Student)
                .WithMany(x => x.BorrowRecords)
                .HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Book)
                .WithMany(x => x.BorrowRecords)
                .HasForeignKey(x => x.BookId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.ApprovedByAdmin)
                .WithMany(x => x.ProcessedBorrowRecords)
                .HasForeignKey(x => x.ApprovedByAdminId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}