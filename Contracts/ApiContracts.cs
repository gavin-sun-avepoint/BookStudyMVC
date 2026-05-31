namespace BookSystemMVC.Contracts;

public record LoginRequest(string Account, string Password, string Role);

public record LoginResponse(string Token, string Role, string DisplayName, DateTime ExpiresAt, int UserId);

public record AdminDashboardDto(int TotalStudents, int TotalBooks, int AvailableBooks, int ActiveBorrowRecords);

public record StudentSummaryDto(int Id, string StudentNumber, string FullName, string? Email, string? Phone, string? Department, DateTime UpdatedAt);

public record BookDto(int Id, string Title, string Isbn, string Author, string? Category, string? Publisher, int Stock, int AvailableCount, DateOnly? PublishedOn, string? CreatedBy, DateTime CreatedAt);

public record BorrowRecordDto(int Id, int StudentId, string StudentNumber, string StudentName, int BookId, string BookTitle, DateTime BorrowedAt, DateTime DueAt, DateTime? ReturnedAt, string ApprovedBy, string? Notes);

public record StudentProfileDto(int Id, string StudentNumber, string FullName, string? Email, string? Phone, string? Department, DateTime CreatedAt, DateTime UpdatedAt);

public record AdminCreateBookRequest(string Title, string Isbn, string Author, string? Category, string? Publisher, int Stock, DateOnly? PublishedOn);

public record AdminUpsertStudentRequest(string StudentNumber, string FullName, string? Email, string? Phone, string? Department, string Password);

public record AdminCreateBorrowRecordRequest(int StudentId, int BookId, DateTime DueAt, string? Notes);

public record StudentUpdateProfileRequest(string FullName, string? Email, string? Phone, string? Department);

public record TokenResult(string Token, DateTime ExpiresAt);