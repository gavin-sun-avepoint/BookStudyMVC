namespace BookSystemMVC.Options;

public class StorageOptions
{
    public const string SectionName = "Storage";

    public string DatabaseDirectory { get; set; } = "runtime-data/db";

    public string DatabaseFileName { get; set; } = "booksystem.db";

    public string LogDirectory { get; set; } = "runtime-data/logs";
}