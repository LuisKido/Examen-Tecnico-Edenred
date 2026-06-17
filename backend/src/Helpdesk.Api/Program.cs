using System.Text.Json.Serialization;
using Helpdesk.Api.Common;
using Helpdesk.Api.Filters;
using Helpdesk.Api.Middleware;
using Helpdesk.Api.Security;
using Helpdesk.Application;
using Helpdesk.Application.Abstractions;
using Helpdesk.Infrastructure;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// --- Logging estructurado (Serilog) ---
builder.Host.UseSerilog((context, config) =>
    config.ReadFrom.Configuration(context.Configuration)
          .Enrich.FromLogContext()
          .WriteTo.Console());

const string CorsPolicy = "frontend";
builder.Services.AddCors(options =>
    options.AddPolicy(CorsPolicy, p => p
        .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? new[] { "http://localhost:4200" })
        .AllowAnyHeader()
        .AllowAnyMethod()));

// --- MVC + validación + enums como string en JSON ---
builder.Services.AddControllers(options =>
    {
        options.Filters.Add<ValidationFilter>();
    })
    .AddJsonOptions(o =>
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Respuesta consistente también para errores de binding del framework.
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = ctx =>
    {
        var errors = ctx.ModelState
            .Where(kvp => kvp.Value!.Errors.Count > 0)
            .ToDictionary(kvp => kvp.Key, kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).ToArray());

        var error = new ApiError
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Error de validación.",
            Errors = errors,
            TraceId = ctx.HttpContext.TraceIdentifier
        };
        return new BadRequestObjectResult(error);
    };
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// --- Swagger ---
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Helpdesk API",
        Version = "v1",
        Description = "API REST de Tickets de Soporte — Examen Técnico Fullstack."
    });

    // Header X-User (stub de auth) visible y enviable desde Swagger UI.
    options.AddSecurityDefinition("X-User", new OpenApiSecurityScheme
    {
        Name = CurrentUser.HeaderName,
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Description = "Email/identificador del usuario (stub de autenticación)."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "X-User" }
            },
            Array.Empty<string>()
        }
    });

    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        options.IncludeXmlComments(xmlPath);
});

var app = builder.Build();

// --- Esquema + seed al arranque ---
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>();
    if (db.Database.IsSqlite())
        await db.Database.MigrateAsync();        // SQLite: aplica migraciones EF Core
    else
        await db.Database.EnsureCreatedAsync();  // SQL Server: crea el esquema desde el modelo
    await DbSeeder.SeedAsync(db);
}

app.UseSerilogRequestLogging();
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseSwagger();
app.UseSwaggerUI(o =>
{
    o.SwaggerEndpoint("/swagger/v1/swagger.json", "Helpdesk API v1");
    o.RoutePrefix = "swagger";
});

app.UseCors(CorsPolicy);
app.MapControllers();

app.Run();

// Expuesto para pruebas de integración con WebApplicationFactory.
public partial class Program { }
