using Microsoft.AspNetCore.Http.Features;

var applicationBuilder = WebApplication.CreateBuilder(args);

applicationBuilder.Services.AddControllers();
applicationBuilder.Services.AddHttpClient();
applicationBuilder.Services.AddEndpointsApiExplorer();
applicationBuilder.Services.AddSwaggerGen(swaggerConfig =>
{
    swaggerConfig.SwaggerDoc("v1", new()
    {
        Title = "Text Analyzer API Gateway",
        Version = "v1",
        Description = "API Gateway for text file analysis system"
    });
});

applicationBuilder.Services.AddCors(corsOptions =>
{
    corsOptions.AddPolicy("AllowAll", policyConfig =>
    {
        policyConfig.AllowAnyOrigin()
                    .AllowAnyMethod()
                    .AllowAnyHeader();
    });
});

applicationBuilder.Services.Configure<FormOptions>(formConfig =>
{
    formConfig.MultipartBodyLengthLimit = 10 * 1024 * 1024;
});

applicationBuilder.Services.Configure<ServiceUrls>(
    applicationBuilder.Configuration.GetSection("Services"));

WebApplication appInstance = applicationBuilder.Build();

if (appInstance.Environment.IsDevelopment())
{
    appInstance.UseSwagger();
    appInstance.UseSwaggerUI(swaggerUiConfig =>
    {
        swaggerUiConfig.SwaggerEndpoint("/swagger/v1/swagger.json", "Text Analyzer API Gateway v1");
        swaggerUiConfig.RoutePrefix = string.Empty;
    });
}

appInstance.UseCors("AllowAll");
appInstance.UseRouting();
appInstance.MapControllers();

appInstance.MapGet("/health", () => Results.Ok(new
{
    Status = "Healthy",
    Timestamp = DateTime.UtcNow
}));

appInstance.Run();

public class ServiceUrls
{
    public string FileStoringService { get; set; } = "http://localhost:5001";
    public string FileAnalysisService { get; set; } = "http://localhost:5002";
}