
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using ShairiStore;
using ShairiStore.Extensions;
using ShairiStore.Repositories;
using ShairiStore.Services;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto;
});

// 1. Define CORS policy
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp",
        policy => policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

// Bind JWT settings
builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("JwtSettings"));

var jwtSettings = builder.Configuration
    .GetSection("JwtSettings")
    .Get<JwtSettings>();

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection is required. Configure it locally or through a production environment variable.");
}

if (jwtSettings is null ||
    string.IsNullOrWhiteSpace(jwtSettings.Key) ||
    string.IsNullOrWhiteSpace(jwtSettings.Issuer) ||
    string.IsNullOrWhiteSpace(jwtSettings.Audience))
{
    throw new InvalidOperationException(
        "JwtSettings:Key, JwtSettings:Issuer, and JwtSettings:Audience are required.");
}

// Use explicit production server version; auto-detect local MySQL/MariaDB.
var serverVersionSetting = builder.Configuration["Database:ServerVersion"];
var serverVersion = string.IsNullOrWhiteSpace(serverVersionSetting)
    ? ServerVersion.AutoDetect(connectionString)
    : ServerVersion.Parse(serverVersionSetting);

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseMySql(connectionString, serverVersion);
});

// Add Identity with roles
builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

// JWT Authentication
var keyBytes = Encoding.UTF8.GetBytes(jwtSettings.Key);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme =
        JwtBearerDefaults.AuthenticationScheme;

    options.DefaultChallengeScheme =
        JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    options.SaveToken = true;

    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings.Issuer,
        ValidAudience = jwtSettings.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
        ClockSkew = TimeSpan.Zero
    };
});

// Register Repositories via Extension
builder.Services.AddRepositories();
builder.Services.AddHelperSerivces();

// Register Notification Service
builder.Services.AddNotificationRepositories();

builder.Services.AddAuthorization();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler =
            System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;

        options.JsonSerializerOptions.WriteIndented = true;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseForwardedHeaders();

var configuredLogPath = app.Configuration["LogFiles:Path"];
var fallbackLogDirectory = Path.Combine(app.Environment.ContentRootPath, "logs");

ApplicationFileLogger.Write(
    configuredLogPath,
    fallbackLogDirectory,
    "INFO",
    $"Application starting. Environment={app.Environment.EnvironmentName}; ContentRoot={app.Environment.ContentRootPath}");

var runMigrationsOnStartup =
    app.Configuration.GetValue("Database:RunMigrationsOnStartup", true);

// Run migrations on startup unless explicitly disabled for a host/tool process.
try
{
    if (runMigrationsOnStartup)
    {
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Database.Migrate();
        }

        ApplicationFileLogger.Write(
            configuredLogPath,
            fallbackLogDirectory,
            "INFO",
            "Database migrations completed.");
    }
    else
    {
        ApplicationFileLogger.Write(
            configuredLogPath,
            fallbackLogDirectory,
            "INFO",
            "Database migrations skipped by configuration.");
    }
}
catch (Exception exception)
{
    app.Logger.LogCritical(exception, "Database migration failed.");
    ApplicationFileLogger.Write(
        configuredLogPath,
        fallbackLogDirectory,
        "CRITICAL",
        $"Database migration failed. {exception}");
    throw;
}

app.Use(async (context, next) =>
{
    var stopwatch = System.Diagnostics.Stopwatch.StartNew();
    var traceId = context.TraceIdentifier;
    var requestDescription =
        $"{context.Request.Method} {context.Request.Path}";

    app.Logger.LogInformation(
        "Request started: {Method} {Path}",
        context.Request.Method,
        context.Request.Path);

    ApplicationFileLogger.Write(
        configuredLogPath,
        fallbackLogDirectory,
        "INFO",
        $"Request started. TraceId={traceId}; {requestDescription}");

    try
    {
        await next(context);

        stopwatch.Stop();
        app.Logger.LogInformation(
            "Request completed: {Method} {Path} -> {StatusCode} in {ElapsedMs}ms",
            context.Request.Method,
            context.Request.Path,
            context.Response.StatusCode,
            stopwatch.ElapsedMilliseconds);

        ApplicationFileLogger.Write(
            configuredLogPath,
            fallbackLogDirectory,
            "INFO",
            $"Request completed. TraceId={traceId}; {requestDescription}; Status={context.Response.StatusCode}; ElapsedMs={stopwatch.ElapsedMilliseconds}");
    }
    catch (Exception exception)
    {
        stopwatch.Stop();
        app.Logger.LogError(
            exception,
            "Unhandled request exception: {Method} {Path}",
            context.Request.Method,
            context.Request.Path);

        ApplicationFileLogger.Write(
            configuredLogPath,
            fallbackLogDirectory,
            "ERROR",
            $"Unhandled request exception. TraceId={traceId}; {requestDescription}; Status=500; Exception={exception}");

        if (!context.Response.HasStarted)
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new
            {
                error = "An unexpected error occurred.",
                traceId
            });
        }
    }
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHttpsRedirection();
}

// 2. Configure middleware pipeline
app.UseRouting();

app.UseCors("AllowReactApp");

app.UseAuthentication();
app.UseAuthorization();

// Serve wwwroot by default
app.UseStaticFiles();

var uploadBasePath = builder.Configuration["UploadStorage:BasePath"];

if (string.IsNullOrWhiteSpace(uploadBasePath))
{
    uploadBasePath = Path.Combine(
        builder.Environment.ContentRootPath,
        "wwwroot",
        "uploads");
}

var uploadRequestPath = builder.Configuration["UploadStorage:RequestPath"];

if (string.IsNullOrWhiteSpace(uploadRequestPath))
{
    uploadRequestPath = "/uploads";
}

Directory.CreateDirectory(uploadBasePath);

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadBasePath),
    RequestPath = uploadRequestPath
});

app.MapControllers();

try
{
    using (var scope = app.Services.CreateScope())
    {
        await IdentityDataSeeder.SeedRolesAsync(scope.ServiceProvider);
    }

    ApplicationFileLogger.Write(
        configuredLogPath,
        fallbackLogDirectory,
        "INFO",
        "Identity role seeding completed.");
}
catch (Exception exception)
{
    app.Logger.LogCritical(exception, "Identity role seeding failed.");
    ApplicationFileLogger.Write(
        configuredLogPath,
        fallbackLogDirectory,
        "CRITICAL",
        $"Identity role seeding failed. {exception}");
    throw;
}

app.Run();
