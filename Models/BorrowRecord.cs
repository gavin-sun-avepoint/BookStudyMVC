namespace BookSystemMVC.Models;

public class BorrowRecord
{
    public int Id { get; set; }

    public int StudentId { get; set; }

    public Student? Student { get; set; }

    public int BookId { get; set; }

    public Book? Book { get; set; }

    public int ApprovedByAdminId { get; set; }

    public Admin? ApprovedByAdmin { get; set; }

    public DateTime BorrowedAt { get; set; }

    public DateTime DueAt { get; set; }

    public DateTime? ReturnedAt { get; set; }

    public string? Notes { get; set; }
}