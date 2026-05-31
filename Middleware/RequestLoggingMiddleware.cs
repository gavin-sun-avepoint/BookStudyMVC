using System.Diagnostics;
using BookSystemMVC.Services;

namespace BookSystemMVC.Middleware;

public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;

    public RequestLoggingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IRequestLogWriter logWriter)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            var userName = context.User.Identity?.IsAuthenticated == true
                ? context.User.Identity?.Name ?? "Unknown"
                : "Anonymous";

            var message = string.Join(" | ",
                DateTime.UtcNow.ToString("O"),
                $"{context.Request.Method} {context.Request.Path}{context.Request.QueryString}",
                $"Status={context.Response.StatusCode}",
                $"IP={context.Connection.RemoteIpAddress}",
                $"User={userName}",
                $"Elapsed={stopwatch.ElapsedMilliseconds}ms");

            await logWriter.WriteAsync(message, context.RequestAborted);
        }
    }
}