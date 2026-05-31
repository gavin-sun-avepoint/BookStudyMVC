using BookSystemMVC.Contracts;
using BookSystemMVC.Data;
using BookSystemMVC.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BookSystemMVC.Services;

public interface IAdminService
{
    Task<AdminDashboardDto> GetOverviewAsync();
    Task<IReadOnlyList<StudentSummaryDto>> GetStudentsAsync();
    Task<StudentSummaryDto> CreateStudentAsync(AdminUpsertStudentRequest request);
    Task<StudentSummaryDto?> UpdateStudentAsync(int id, AdminUpsertStudentRequest request);
    Task<IReadOnlyList<BookDto>> GetBooksAsync();
    Task<BookDto> AddBookAsync(AdminCreateBookRequest request, int adminId);
    Task<IReadOnlyList<BorrowRecordDto>> GetBorrowRecordsAsync();
    Task<BorrowRecordDto> AddBorrowRecordAsync(AdminCreateBorrowRecordRequest request, int adminId);
    Task<BorrowRecordDto?> MarkReturnedAsync(int recordId);
}

public class AdminService : IAdminService
{
    private readonly BookSystemContext _context;
    private readonly IPasswordHasher<Student> _studentHasher;
    private readonly ISystemClock _clock;

    public AdminService(BookSystemContext context, IPasswordHasher<Student> studentHasher, ISystemClock clock)
    {
        _context = context;
        _studentHasher = studentHasher;
        _clock = clock;
    }

    public async Task<AdminDashboardDto> GetOverviewAsync()
    {
        return new AdminDashboardDto(
            await _context.Students.CountAsync(),
            await _context.Books.CountAsync(),
            await _context.Books.SumAsync(x => x.AvailableCount),
            await _context.BorrowRecords.CountAsync(x => x.ReturnedAt == null));
    }

    public async Task<IReadOnlyList<StudentSummaryDto>> GetStudentsAsync()
    {
        return await _context.Students
            .OrderBy(x => x.StudentNumber)
            .Select(x => new StudentSummaryDto(x.Id, x.StudentNumber, x.FullName, x.Email, x.Phone, x.Department, x.UpdatedAt))
            .ToListAsync();
    }

    public async Task<StudentSummaryDto> CreateStudentAsync(AdminUpsertStudentRequest request)
    {
        await EnsureUniqueStudentNumberAsync(request.StudentNumber, null);

        var student = new Student
        {
            StudentNumber = request.StudentNumber.Trim(),
            FullName = request.FullName.Trim(),
            Email = request.Email?.Trim(),
            Phone = request.Phone?.Trim(),
            Department = request.Department?.Trim(),
            CreatedAt = _clock.UtcNow,
            UpdatedAt = _clock.UtcNow
        };
        student.PasswordHash = _studentHasher.HashPassword(student, request.Password.Trim());

        _context.Students.Add(student);
        await _context.SaveChangesAsync();
        return MapStudent(student);
    }

    public async Task<StudentSummaryDto?> UpdateStudentAsync(int id, AdminUpsertStudentRequest request)
    {
        var student = await _context.Students.FirstOrDefaultAsync(x => x.Id == id);
        if (student is null)
        {
            return null;
        }

        await EnsureUniqueStudentNumberAsync(request.StudentNumber, id);

        student.StudentNumber = request.StudentNumber.Trim();
        student.FullName = request.FullName.Trim();
        student.Email = request.Email?.Trim();
        student.Phone = request.Phone?.Trim();
        student.Department = request.Department?.Trim();
        student.UpdatedAt = _clock.UtcNow;

        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            student.PasswordHash = _studentHasher.HashPassword(student, request.Password.Trim());
        }

        await _context.SaveChangesAsync();
        return MapStudent(student);
    }

    public async Task<IReadOnlyList<BookDto>> GetBooksAsync()
    {
        return await _context.Books
            .Include(x => x.CreatedByAdmin)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new BookDto(
                x.Id,
                x.Title,
                x.Isbn,
                x.Author,
                x.Category,
                x.Publisher,
                x.Stock,
                x.AvailableCount,
                x.PublishedOn,
                x.CreatedByAdmin != null ? x.CreatedByAdmin.FullName : null,
                x.CreatedAt))
            .ToListAsync();
    }

    public async Task<BookDto> AddBookAsync(AdminCreateBookRequest request, int adminId)
    {
        if (request.Stock <= 0)
        {
            throw new InvalidOperationException("库存必须大于 0。");
        }

        var exists = await _context.Books.AnyAsync(x => x.Isbn == request.Isbn.Trim());
        if (exists)
        {
            throw new InvalidOperationException("ISBN 已存在。");
        }

        var book = new Book
        {
            Title = request.Title.Trim(),
            Isbn = request.Isbn.Trim(),
            Author = request.Author.Trim(),
            Category = request.Category?.Trim(),
            Publisher = request.Publisher?.Trim(),
            Stock = request.Stock,
            AvailableCount = request.Stock,
            PublishedOn = request.PublishedOn,
            CreatedByAdminId = adminId,
            CreatedAt = _clock.UtcNow
        };

        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var admin = await _context.Admins.FirstOrDefaultAsync(x => x.Id == adminId);
        return new BookDto(book.Id, book.Title, book.Isbn, book.Author, book.Category, book.Publisher, book.Stock, book.AvailableCount, book.PublishedOn, admin?.FullName, book.CreatedAt);
    }

    public async Task<IReadOnlyList<BorrowRecordDto>> GetBorrowRecordsAsync()
    {
        return await _context.BorrowRecords
            .Include(x => x.Student)
            .Include(x => x.Book)
            .Include(x => x.ApprovedByAdmin)
            .OrderByDescending(x => x.BorrowedAt)
            .Select(x => new BorrowRecordDto(
                x.Id,
                x.StudentId,
                x.Student!.StudentNumber,
                x.Student.FullName,
                x.BookId,
                x.Book!.Title,
                x.BorrowedAt,
                x.DueAt,
                x.ReturnedAt,
                x.ApprovedByAdmin!.FullName,
                x.Notes))
            .ToListAsync();
    }

    public async Task<BorrowRecordDto> AddBorrowRecordAsync(AdminCreateBorrowRecordRequest request, int adminId)
    {
        var student = await _context.Students.FirstOrDefaultAsync(x => x.Id == request.StudentId)
            ?? throw new InvalidOperationException("学生不存在。");

        var book = await _context.Books.FirstOrDefaultAsync(x => x.Id == request.BookId)
            ?? throw new InvalidOperationException("图书不存在。");

        if (book.AvailableCount <= 0)
        {
            throw new InvalidOperationException("当前图书无可借库存。");
        }

        var admin = await _context.Admins.FirstOrDefaultAsync(x => x.Id == adminId)
            ?? throw new InvalidOperationException("管理员不存在。");

        book.AvailableCount -= 1;
        var record = new BorrowRecord
        {
            StudentId = student.Id,
            BookId = book.Id,
            ApprovedByAdminId = admin.Id,
            BorrowedAt = _clock.UtcNow,
            DueAt = request.DueAt,
            Notes = request.Notes?.Trim()
        };

        _context.BorrowRecords.Add(record);
        await _context.SaveChangesAsync();

        return new BorrowRecordDto(record.Id, student.Id, student.StudentNumber, student.FullName, book.Id, book.Title, record.BorrowedAt, record.DueAt, record.ReturnedAt, admin.FullName, record.Notes);
    }

    public async Task<BorrowRecordDto?> MarkReturnedAsync(int recordId)
    {
        var record = await _context.BorrowRecords
            .Include(x => x.Student)
            .Include(x => x.Book)
            .Include(x => x.ApprovedByAdmin)
            .FirstOrDefaultAsync(x => x.Id == recordId);

        if (record is null)
        {
            return null;
        }

        if (record.ReturnedAt is null)
        {
            record.ReturnedAt = _clock.UtcNow;
            record.Book!.AvailableCount += 1;
            await _context.SaveChangesAsync();
        }

        return new BorrowRecordDto(record.Id, record.StudentId, record.Student!.StudentNumber, record.Student.FullName, record.BookId, record.Book!.Title, record.BorrowedAt, record.DueAt, record.ReturnedAt, record.ApprovedByAdmin!.FullName, record.Notes);
    }

    private async Task EnsureUniqueStudentNumberAsync(string studentNumber, int? currentId)
    {
        var normalized = studentNumber.Trim();
        var exists = await _context.Students.AnyAsync(x => x.StudentNumber == normalized && (!currentId.HasValue || x.Id != currentId));
        if (exists)
        {
            throw new InvalidOperationException("学号已存在。");
        }
    }

    private static StudentSummaryDto MapStudent(Student student)
    {
        return new StudentSummaryDto(student.Id, student.StudentNumber, student.FullName, student.Email, student.Phone, student.Department, student.UpdatedAt);
    }
}