using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Polly;
using Polly.Extensions.Http;
using Serilog;
using RedditAnalyzer.Models;
using RedditAnalyzer.Services;

// 1. ІНІЦІАЛІЗАЦІЯ СИСТЕМИ ТЕЛЕМЕТРІЇ
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .WriteTo.File("logs/out.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    Log.Information("QCA Forge: Запуск послідовності ініціалізації...");
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();

    // 2. РЕЄСТРАЦІЯ СЕРВІСІВ
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();

    // 3. ВСТАНОВЛЕННЯ КІНЕТИЧНИХ ЩИТІВ (HttpClient + Polly + User-Agent Patch)
    builder.Services.AddHttpClient<IRedditAnalyzerService, RedditAnalyzerService>(client => 
    {
        // Патч для обходу Anti-Bot Reddit
        client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "QCARedditAnalyzer/1.0 (Architecture by Pavlo Radko)");
    })
    .SetHandlerLifetime(TimeSpan.FromMinutes(5))
    .AddPolicyHandler(GetRetryPolicy())
    .AddPolicyHandler(GetCircuitBreakerPolicy());

    builder.Services.AddCors(options =>
    {
        options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
    });

    var app = builder.Build();

    // 4. НАЛАШТУВАННЯ MIDDLEWARE
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseCors();
    app.UseDefaultFiles();
    app.UseStaticFiles(); 

    // 5. МАРШРУТИЗАЦІЯ
    app.MapPost("/api/analyze", async ([FromBody] AnalyzeRequest request, IRedditAnalyzerService service) =>
    {
        if (request?.Items == null || !request.Items.Any())
            return Results.BadRequest("Масив сабреддітів порожній.");

        var result = await service.AnalyzeAsync(request);
        return Results.Ok(result);
    });

    app.MapPost("/api/analyze/download", async ([FromBody] AnalyzeRequest request, IRedditAnalyzerService service) =>
    {
        if (request?.Items == null || !request.Items.Any())
            return Results.BadRequest("Масив сабреддітів порожній.");

        var result = await service.AnalyzeAsync(request);
        var jsonBytes = JsonSerializer.SerializeToUtf8Bytes(result, new JsonSerializerOptions { WriteIndented = true });
        return Results.File(jsonBytes, "application/json", "analysis.json");
    });

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "QCA Forge: Критичний збій.");
}
finally
{
    Log.CloseAndFlush();
}

// ПОЛІТИКИ POLLY
static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy() =>
    HttpPolicyExtensions.HandleTransientHttpError()
        .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));

static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy() =>
    HttpPolicyExtensions.HandleTransientHttpError()
        .CircuitBreakerAsync(5, TimeSpan.FromSeconds(30));