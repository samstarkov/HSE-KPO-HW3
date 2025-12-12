using Microsoft.EntityFrameworkCore;
using FileAnalysisService.Data;
using FileAnalysisService.Services;
using FileAnalysisService.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { 
        Title = "File Analysis Service", 
        Version = "v1",
        Description = "Сервис для анализа текстовых файлов"
    });
});

builder.Services.AddDbContext<FileAnalysisContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"),
        npgsqlOptions => npgsqlOptions.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(30),
            errorCodesToAdd: null));
});

builder.Services.AddScoped<ITextAnalysisService, TextAnalysisService>();
builder.Services.AddScoped<IComparisonService, ComparisonService>();
builder.Services.AddHttpClient<IFileStorageClient, FileStorageClient>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<FileAnalysisContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    
    try
    {
        logger.LogInformation("Attempting to connect to database...");
        var retryCount = 0;
        while (retryCount < 30)
        {
            try
            {
                await context.Database.CanConnectAsync();
                logger.LogInformation("Database connection successful");
                break;
            }
            catch (Exception ex)
            {
                retryCount++;
                logger.LogWarning($"Database connection attempt {retryCount}/30 failed: {ex.Message}");
                await Task.Delay(2000);
            }
        }
        
        if (retryCount >= 30)
        {
            logger.LogError("Failed to connect to database after 30 attempts");
            throw new Exception("Database connection timeout");
        }
        
        logger.LogInformation("Applying database migrations...");
        await context.Database.MigrateAsync();
        logger.LogInformation("Database migrations applied successfully");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error during database migration");
    }
}

app.UseCors("AllowAll");
app.UseRouting();
app.MapControllers();

app.MapGet("/health", async (FileAnalysisContext context, ILogger<Program> logger) =>
{
    try
    {
        await context.Database.CanConnectAsync();
        logger.LogInformation("Health check: Database connected");
        return Results.Ok(new { 
            Status = "Healthy", 
            Database = "Connected", 
            Timestamp = DateTime.UtcNow,
            Service = "File Analysis Service"
        });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Health check: Database connection failed");
        return Results.Problem("Database connection failed");
    }
});

app.Run("http://0.0.0.0:8080");
