namespace BookSystemMVC.Models;

public class Admin
{
    public int Id { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public ICollection<Book> CreatedBooks { get; set; } = new List<Book>();

    public ICollection<BorrowRecord> ProcessedBorrowRecords { get; set; } = new List<BorrowRecord>();
}