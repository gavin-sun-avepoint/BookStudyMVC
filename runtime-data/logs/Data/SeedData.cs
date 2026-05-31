using BookSystemMVC.Models;
using BookSystemMVC.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BookSystemMVC.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        var context = serviceProvider.GetRequiredService<BookSystemContext>();
        if (await context.Admins.AnyAsync())
        {
            return;
        }

        var adminHasher = serviceProvider.GetRequiredService<IPasswordHasher<Admin>>();
        var studentHasher = serviceProvider.GetRequiredService<IPasswordHasher<Student>>();
        var clock = serviceProvider.GetRequiredService<ISystemClock>();
        var now = clock.UtcNow;

        var admin = new Admin
        {
            UserName = "admin",
            FullName = "系统管理员",
            CreatedAt = now
        };
        admin.PasswordHash = adminHasher.HashPassword(admin, "Admin123!");

        var studentOne = new Student
        {
            StudentNumber = "S1001",
            FullName = "李明",
            Email = "liming@example.com",
            Phone = "13800000001",
            Department = "计算机学院",
            CreatedAt = now,
            UpdatedAt = now
        };
        studentOne.PasswordHash = studentHasher.HashPassword(studentOne, "Student123!");

        var studentTwo = new Student
        {
            StudentNumber = "S1002",
            FullName = "王珂",
            Email = "wangke@example.com",
            Phone = "13800000002",
            Department = "信息工程学院",
            CreatedAt = now,
            UpdatedAt = now
        };
        studentTwo.PasswordHash = studentHasher.HashPassword(studentTwo, "Student123!");

        context.Admins.Add(admin);
        context.Students.AddRange(studentOne, studentTwo);
        await context.SaveChangesAsync();

        var books = new[]
        {
            new Book
            {
                Title = "深入理解 ASP.NET Core",
                Isbn = "9787302600011",
                Author = "张晨",
                Category = "后端开发",
                Publisher = "清华大学出版社",
                Stock = 6,
                AvailableCount = 5,
                PublishedOn = new DateOnly(2024, 5, 1),
                CreatedByAdminId = admin.Id,
                CreatedAt = now
            },
            new Book
            {
                Title = "现代数据库设计",
                Isbn = "9787302600012",
                Author = "周毅",
                Category = "数据库",
                Publisher = "电子工业出版社",
                Stock = 4,
                AvailableCount = 4,
                PublishedOn = new DateOnly(2023, 11, 15),
                CreatedByAdminId = admin.Id,
                CreatedAt = now
            },
            new Book
            {
                Title = "JavaScript 交互实战",
                Isbn = "9787302600013",
                Author = "何嘉",
                Category = "前端",
                Publisher = "机械工业出版社",
                Stock = 5,
                AvailableCount = 5,
                PublishedOn = new DateOnly(2024, 8, 20),
                CreatedByAdminId = admin.Id,
                CreatedAt = now
            }
        };

        context.Books.AddRange(books);
        await context.SaveChangesAsync();

        context.BorrowRecords.Add(new BorrowRecord
        {
            StudentId = studentOne.Id,
            BookId = books[0].Id,
            ApprovedByAdminId = admin.Id,
            BorrowedAt = now.AddDays(-3),
            DueAt = now.AddDays(11),
            Notes = "初始示例借阅记录"
        });

        await context.SaveChangesAsync();
    }
}