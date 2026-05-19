using CateringApp.Services;
using System.Security.Claims;

namespace CateringApp.Middleware
{
    public class ExceptionLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionLoggingMiddleware> _logger;

        public ExceptionLoggingMiddleware(RequestDelegate next, ILogger<ExceptionLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        // LogService is injected per-request (scoped) via InvokeAsync parameter injection,
        // not via the constructor, because middleware instances are singletons.
        public async Task InvokeAsync(HttpContext context, LogService logService)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception at {Method} {Path}",
                    context.Request.Method, context.Request.Path);

                var userId = context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
                try
                {
                    await logService.LogAsync(
                        "UnhandledException",
                        $"Method:{context.Request.Method} | Path:{context.Request.Path} | {ex.GetType().Name}: {ex.Message}",
                        userId,
                        "Error");
                }
                catch
                {
                    // Never let a logging failure suppress the original exception.
                }

                throw;
            }
        }
    }
}
