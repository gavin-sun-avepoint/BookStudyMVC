using BookSystemMVC.Contracts;
using BookSystemMVC.Data;
using Microsoft.EntityFrameworkCore;

namespace BookSystemMVC.Services;

public interface IStudentService
{
    Task<StudentProfileDto?> GetProfileAsync(int studentId);
    Task<StudentProfileDto?> UpdateProfileAsync(int studentId, StudentUpdateProfileRequest request);
    Task<IReadOnlyList<BorrowRecordDto>> GetBorrowRecordsAsync(int studentId);
    Task<IReadOnlyList<BookDto>> GetBooksAsync();
}

public class StudentService : IStudentService
{
    private readonly BookSystemContext _context;
    private readonly ISystemClock _clock;

    public StudentService(BookSystemContext context, ISystemClock clock)
    {
        _context = context;
        _clock = clock;
    }

    public async Task<StudentProfileDto?> GetProfileAsync(int studentId)
    {
        return await _context.Students
            .Where(x => x.Id == studentId)
            .Select(x => new StudentProfileDto(x.Id, x.StudentNumber, x.FullName, x.Email, x.Phone, x.Department, x.CreatedAt, x.UpdatedAt))
            .FirstOrDefaultAsync();
    }

    public async Task<StudentProfileDto?> UpdateProfileAsync(int studentId, StudentUpdateProfileRequest request)
    {
        var student = await _context.Students.FirstOrDefaultAsync(x => x.Id == studentId);
        if (student is null)
        {
            return null;
        }

        student.FullName = request.FullName.Trim();
        student.Email = request.Email?.Trim();
        student.Phone = request.Phone?.Trim();
        student.Department = request.Department?.Trim();
        student.UpdatedAt = _clock.UtcNow;

        await _context.SaveChangesAsync();
        return new StudentProfileDto(student.Id, student.StudentNumber, student.FullName, student.Email, student.Phone, student.Department, student.CreatedAt, student.UpdatedAt);
    }

    public async Task<IReadOnlyList<BorrowRecordDto>> GetBorrowRecordsAsync(int studentId)
    {
        return await _context.BorrowRecords
            .Include(x => x.Student)
            .Include(x => x.Book)
            .Include(x => x.ApprovedByAdmin)
            .Where(x => x.StudentId == studentId)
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

    public async Task<IReadOnlyList<BookDto>> GetBooksAsync()
    {
        return await _context.Books
            .Include(x => x.CreatedByAdmin)
            .OrderBy(x => x.Title)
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
}