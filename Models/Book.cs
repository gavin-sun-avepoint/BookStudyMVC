namespace BookSystemMVC.Models;

public class Book
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Isbn { get; set; } = string.Empty;

    public string Author { get; set; } = string.Empty;

    public string? Category { get; set; }

    public string? Publisher { get; set; }

    public int Stock { get; set; }

    public int AvailableCount { get; set; }

    public DateOnly? PublishedOn { get; set; }

    public int CreatedByAdminId { get; set; }

    public Admin? CreatedByAdmin { get; set; }

    public DateTime CreatedAt { get; set; }

    public ICollection<BorrowRecord> BorrowRecords { get; set; } = new List<BorrowRecord>();
}