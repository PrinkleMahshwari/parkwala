using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi; // Swashbuckle.AspNetCore 10.* uses Microsoft.OpenApi v2
using ParkWala.API.Data;
using ParkWala.API.Helpers;
using ParkWala.API.Middleware;
using ParkWala.API.Services;
using Serilog;
using Serilog.Events;

// Load local .env into environment variables before configuration builds (OS/host env vars still take precedence)
EnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

// 0. Kestrel Hardening (no Server header, 10 MB body cap)
builder.WebHost.ConfigureKestrel(k =>
{
    k.AddServerHeader = false;
    k.Limits.MaxRequestBodySize = 10 * 1024 * 1024;
});

// 1. Structured Logging (Console + compact rolling file outside wwwroot)
var logDir = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "Logs");
Directory.CreateDirectory(logDir);
builder.Host.UseSerilog((_, lc) => lc
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .WriteTo.Console()
    .WriteTo.File(
        Path.Combine(logDir, "parkwala-.log"),
        rollingInterval: RollingInterval.Day,
        fileSizeLimitBytes: 5_000_000,
        rollOnFileSizeLimit: true,
        retainedFileCountLimit: 7));

// 2. Forwarded headers for reverse proxies (MonsterASP.NET / IIS)
builder.Services.Configure<ForwardedHeadersOptions>(opt =>
{
    opt.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    opt.ForwardLimit = 1;
});

// 3. Strictly ONE ApplicationDbContext (key: ParkWalaDbConnection)
builder.Services.AddDbContext<ApplicationDbContext>(opt =>
    opt.UseSqlServer(
        builder.Configuration.GetConnectionString("ParkWalaDbConnection"),
        sql => sql.EnableRetryOnFailure(3)));

// 4. Controllers + Uniform Validation Errors + Circular Reference Protection + Enum Strings
builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(kvp => kvp.Value?.Errors.Count > 0)
            .ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value!.Errors
                    .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid input value." : e.ErrorMessage)
                    .ToArray());

        return new BadRequestObjectResult(new
        {
            status = StatusCodes.Status400BadRequest,
            error = "Validation Failed",
            message = "One or more input fields are invalid.",
            errors,
            traceId = context.HttpContext.TraceIdentifier
        });
    };
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient("Brevo", c => c.Timeout = TimeSpan.FromSeconds(10));

// 5. Built-in Rate Limiting (zero extra packages)
static string ClientIp(HttpContext ctx) =>
    ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Global cap across API (skips Swagger & /api/health)
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        if (context.Request.Path.StartsWithSegments("/swagger") ||
            context.Request.Path.StartsWithSegments("/api/health"))
        {
            return RateLimitPartition.GetNoLimiter("exempt");
        }

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: ClientIp(context),
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 100,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            });
    });

    options.AddPolicy("auth", context =>
        RateLimitPartition.GetFixedWindowLimiter(ClientIp(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

    options.AddPolicy("public-forms", context =>
        RateLimitPartition.GetFixedWindowLimiter(ClientIp(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

    options.AddPolicy("uploads", context =>
        RateLimitPartition.GetFixedWindowLimiter(ClientIp(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

    options.OnRejected = async (context, cancellationToken) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter =
                ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
        }

        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsync(
            JsonSerializer.Serialize(new
            {
                status = StatusCodes.Status429TooManyRequests,
                error = "Too Many Requests",
                message = "Rate limit exceeded. Please wait a moment and try again.",
                traceId = context.HttpContext.TraceIdentifier
            }),
            cancellationToken);
    };
});

// 6. Core Auth, Shared & Domain Services (All Active)
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IActivityLogService, ActivityLogService>();
builder.Services.AddScoped<IEmailService, BrevoEmailService>();
builder.Services.AddSingleton<IQrCodeService, QrCodeService>();
builder.Services.AddSingleton<IFileStorageService, FileStorageService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<IVehicleService, VehicleService>();
builder.Services.AddScoped<IPaymentMethodService, PaymentMethodService>();
builder.Services.AddScoped<IFeedbackService, FeedbackService>();
builder.Services.AddScoped<IQueryService, QueryService>();
builder.Services.AddScoped<IAdminAnalyticsService, AdminAnalyticsService>();

// 7. Keyed Simulated Payment Processors (15% Commission Split via BookingService)
builder.Services.AddKeyedScoped<IPaymentProcessor, JazzCashProcessor>("JazzCash");
builder.Services.AddKeyedScoped<IPaymentProcessor, EasyPaisaProcessor>("EasyPaisa");
builder.Services.AddKeyedScoped<IPaymentProcessor, NayaPayProcessor>("NayaPay");
builder.Services.AddKeyedScoped<IPaymentProcessor, CardPaymentProcessor>("DebitCreditCard");

// 8. Dual Authentication: JWT Bearer + Google OAuth 2.0 (/signin-google)
var jwtKey = builder.Configuration["Jwt:Key"];
var googleClientId = builder.Configuration["GoogleAuth:ClientId"];
var googleClientSecret = builder.Configuration["GoogleAuth:ClientSecret"];

if (!builder.Environment.IsDevelopment() && (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32))
{
    throw new InvalidOperationException("Production requires Jwt__Key to be set and at least 32 characters long.");
}

var isJwtConfigured = !string.IsNullOrWhiteSpace(jwtKey);
var isGoogleConfigured = !string.IsNullOrWhiteSpace(googleClientId)
                      && !string.IsNullOrWhiteSpace(googleClientSecret);

if (isJwtConfigured)
{
    var authBuilder = builder.Services.AddAuthentication(opt =>
    {
        opt.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        opt.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "ParkWala.API",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "ParkWala.Client",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey!)),
            NameClaimType = ClaimTypes.NameIdentifier,
            RoleClaimType = ClaimTypes.Role,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

    if (isGoogleConfigured)
    {
        authBuilder
            .AddCookie("ExternalCookie")
            .AddGoogle(opt =>
            {
                opt.SignInScheme = "ExternalCookie";
                opt.ClientId = googleClientId!;
                opt.ClientSecret = googleClientSecret!;
                opt.CallbackPath = "/signin-google";
            });
    }
}

// 9. CORS + Swagger (Enabled in BOTH Development and Production)
var rawOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
var allowedOrigins = rawOrigins?
    .Where(o => !string.IsNullOrWhiteSpace(o))
    .Select(o => o.Trim().TrimEnd('/'))
    .ToArray();

if (allowedOrigins is null || allowedOrigins.Length == 0)
{
    allowedOrigins = ["http://localhost:5173",
        "https://parkwala.vercel.app/",
    ];
}

builder.Services.AddCors(opt => opt.AddPolicy("ParkWalaCors", p =>
    p.WithOrigins(allowedOrigins)
     .AllowAnyHeader()
     .AllowAnyMethod()
     .AllowCredentials()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "ParkWala API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste your JWT token here (without 'Bearer ' prefix)."
    });
    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

// Ensure public upload path exists before UseStaticFiles()
Directory.CreateDirectory(Path.Combine(app.Environment.ContentRootPath, "wwwroot", "uploads", "spaces"));

// 10. HTTP Pipeline (Order matters!)
app.UseForwardedHeaders();
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseSerilogRequestLogging();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

// Uniform JSON for bare 401/403/404/405 responses on /api/*
app.UseStatusCodePages(async statusContext =>
{
    var http = statusContext.HttpContext;
    if (!http.Request.Path.StartsWithSegments("/api") || http.Response.HasStarted)
        return;

    http.Response.ContentType = "application/json";
    var code = http.Response.StatusCode;
    await http.Response.WriteAsync(JsonSerializer.Serialize(new
    {
        status = code,
        error = code switch
        {
            401 => "Unauthorized",
            403 => "Forbidden",
            404 => "Not Found",
            405 => "Method Not Allowed",
            _ => "Request Error"
        },
        traceId = http.TraceIdentifier
    }));
});

app.UseSwagger();
app.UseSwaggerUI();
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseCors("ParkWalaCors");
app.UseRateLimiter(); // After CORS so 429 responses still carry CORS headers
if (isJwtConfigured)
{
    app.UseAuthentication();
}
app.UseAuthorization();
app.MapControllers();

// Free UptimeRobot / quick DB health check endpoint
app.MapGet("/api/health", async (ApplicationDbContext db) =>
{
    var canConnect = await db.Database.CanConnectAsync();
    var payload = new
    {
        status = canConnect ? "Healthy" : "Unhealthy",
        database = canConnect ? "Connected" : "Unreachable",
        environment = app.Environment.EnvironmentName,
        timestampUtc = DateTime.UtcNow
    };
    return canConnect ? Results.Ok(payload) : Results.Json(payload, statusCode: 503);
}).AllowAnonymous().DisableRateLimiting();

await DbSeeder.SeedAdminAsync(app.Services);
app.Run();