using System.Text;
using BookSystemMVC.Options;
using Microsoft.Extensions.Options;

namespace BookSystemMVC.Services;

public interface IRequestLogWriter
{
    Task WriteAsync(string message, CancellationToken cancellationToken = default);
}

public sealed class FileRequestLogWriter : IRequestLogWriter, IDisposable
{
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly string _logDirectory;

    public FileRequestLogWriter(IOptions<StorageOptions> options, IWebHostEnvironment environment)
    {
        _logDirectory = Path.GetFullPath(Path.Combine(environment.ContentRootPath, options.Value.LogDirectory));
        Directory.CreateDirectory(_logDirectory);
    }

    public async Task WriteAsync(string message, CancellationToken cancellationToken = default)
    {
        var filePath = Path.Combine(_logDirectory, $"requests-{DateTime.UtcNow:yyyyMMdd}.log");
        await _writeLock.WaitAsync(cancellationToken);
        try
        {
            await File.AppendAllTextAsync(filePath, message + Environment.NewLine, Encoding.UTF8, cancellationToken);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public void Dispose()
    {
        _writeLock.Dispose();
    }
}