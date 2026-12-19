using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace ParkWala.API.Middleware
{
    public class ForbiddenException : Exception
    {
        public ForbiddenException(string message) : base(message) { }
    }

    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;
        private readonly IHostEnvironment _env;

        public GlobalExceptionMiddleware(
            RequestDelegate next,
            ILogger<GlobalExceptionMiddleware> logger,
            IHostEnvironment env)
        {
            _next = next;
            _logger = logger;
            _env = env;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                if (!context.Response.HasStarted)
                {
                    context.Response.StatusCode = 499; // Client Closed Request
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception on {Method} {Path}",
                    context.Request.Method, context.Request.Path);

                if (context.Response.HasStarted)
                {
                    _logger.LogWarning("Response already started for {Method} {Path}; cannot write JSON error body.",
                        context.Request.Method, context.Request.Path);
                    throw;
                }

                await WriteErrorResponseAsync(context, ex);
            }
        }

        private async Task WriteErrorResponseAsync(HttpContext context, Exception ex)
        {
            var (statusCode, title) = ex switch
            {
                ArgumentException or InvalidOperationException => (HttpStatusCode.BadRequest, "Bad Request"),
                UnauthorizedAccessException => (HttpStatusCode.Unauthorized, "Unauthorized"),
                ForbiddenException => (HttpStatusCode.Forbidden, "Forbidden"),
                KeyNotFoundException => (HttpStatusCode.NotFound, "Not Found"),
                DbUpdateException => (HttpStatusCode.Conflict, "Database Conflict"),
                _ => (HttpStatusCode.InternalServerError, "Internal Server Error")
            };

            context.Response.ContentType = "application/json";
            context.Response.StatusCode = (int)statusCode;

            var message = statusCode switch
            {
                HttpStatusCode.InternalServerError when !_env.IsDevelopment()
                    => "An unexpected server error occurred.",
                HttpStatusCode.Conflict when !_env.IsDevelopment()
                    => "A database conflict occurred. Please verify your request and try again.",
                _ => ex.Message
            };

            var payload = new
            {
                status = (int)statusCode,
                error = title,
                message,
                traceId = context.TraceIdentifier
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
        }
    }
}