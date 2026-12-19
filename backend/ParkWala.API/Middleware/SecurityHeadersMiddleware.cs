namespace ParkWala.API.Middleware
{
    public class SecurityHeadersMiddleware
    {
        private readonly RequestDelegate _next;

        public SecurityHeadersMiddleware(RequestDelegate next) => _next = next;

        public Task InvokeAsync(HttpContext context)
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.Remove("Server");
                headers.Remove("X-Powered-By");

                headers["X-Content-Type-Options"] = "nosniff";
                headers["X-Frame-Options"] = "DENY";
                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
                headers["X-XSS-Protection"] = "0";

                if (context.Request.Path.StartsWithSegments("/api"))
                    headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none';";

                return Task.CompletedTask;
            });

            return _next(context);
        }
    }
}