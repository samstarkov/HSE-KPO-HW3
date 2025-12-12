using Microsoft.EntityFrameworkCore;
using FileStoringService.Data;
using FileStoringService.Services;
using FileStoringService.Services.Interfaces;

WebApplicationBuilder applicationBuilder = WebApplication.CreateBuilder(args);

applicationBuilder.Services.AddControllers();
applicationBuilder.Services.AddEndpointsApiExplorer();
applicationBuilder.Services.AddSwaggerGen(swaggerConfig =>
{
    swaggerConfig.SwaggerDoc("v1", new()
    {
        Title = "File Storing Service",
        Version = "v1",
        Description = "Service for storing and managing files"
    });
});

applicationBuilder.Services.AddDbContext<FileStorageContext>(dbContextOptions =>
{
    dbContextOptions.UseNpgsql(applicationBuilder.Configuration.GetConnectionString("DefaultConnection"),
        npgsqlOptions => npgsqlOptions.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(30),
            errorCodesToAdd: null));
});

applicationBuilder.Services.AddScoped<IFileStorageService, FileStorageService>();
applicationBuilder.Services.AddScoped<IFileHashService, FileHashService>();

applicationBuilder.Services.AddCors(corsOptions =>
{
    corsOptions.AddPolicy("AllowAll", policyConfig =>
    {
        policyConfig.AllowAnyOrigin()
                    .AllowAnyMethod()
                    .AllowAnyHeader();
    });
});

WebApplication appInstance = applicationBuilder.Build();

if (appInstance.Environment.IsDevelopment())
{
    appInstance.UseSwagger();
    appInstance.UseSwaggerUI();
}

using (IServiceScope serviceScope = appInstance.Services.CreateScope())
{
    FileStorageContext dbContext = serviceScope.ServiceProvider.GetRequiredService<FileStorageContext>();
    ILogger<Program> programLogger = serviceScope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        programLogger.LogInformation("Attempting to connect to database...");
        int connectionRetryCount = 0;
        while (connectionRetryCount < 30)
        {
            try
            {
                await dbContext.Database.CanConnectAsync();
                programLogger.LogInformation("Database connection successful");
                break;
            }
            catch (Exception connectionEx)
            {
                connectionRetryCount++;
                programLogger.LogWarning($"Database connection attempt {connectionRetryCount}/30 failed: {connectionEx.Message}");
                await Task.Delay(2000);
            }
        }

        if (connectionRetryCount >= 30)
        {
            programLogger.LogError("Failed to connect to database after 30 attempts");
            throw new Exception("Database connection timeout");
        }

        programLogger.LogInformation("Applying database migrations...");
        await dbContext.Database.MigrateAsync();
        programLogger.LogInformation("Database migrations applied successfully");
    }
    catch (Exception migrationEx)
    {
        programLogger.LogError(migrationEx, "Error during database migration");
    }
}

appInstance.UseCors("AllowAll");
appInstance.UseRouting();
appInstance.MapControllers();

appInstance.MapGet("/health", async (FileStorageContext dbContext, ILogger<Program> healthLogger) =>
{
    try
    {
        await dbContext.Database.CanConnectAsync();
        healthLogger.LogInformation("Health check: Database connected");
        return Results.Ok(new
        {
            Status = "Healthy",
            Database = "Connected",
            Timestamp = DateTime.UtcNow,
            Service = "File Storage Service"
        });
    }
    catch (Exception healthEx)
    {
        healthLogger.LogError(healthEx, "Health check: Database connection failed");
        return Results.Problem("Database connection failed");
    }
});

appInstance.Run("http://0.0.0.0:8080");