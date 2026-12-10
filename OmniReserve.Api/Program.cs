
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.OpenApi.Models;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using OmniReserve.Infrastructure.Security;
using Serilog;
using Serilog.Formatting.Compact;

// ==========================================
// 1. CONFIGURACIÓN DE SERILOG AL ARRANQUE
// ==========================================

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(new RenderedCompactJsonFormatter())
    .CreateLogger();

try
{
    Log.Information("Iniciando la aplicación OmniReserve...");

    var builder = WebApplication.CreateBuilder(args);

    // Configurar Serilog como proveedor de logs de ASP.NET Core
    builder.Host.UseSerilog();

    // ==========================================
    // 2. CONFIGURACIÓN DE SERVICIOS
    // ==========================================

    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();

    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    // ==========================================
    // 3. CONFIGURACIÓN JWT
    // ==========================================

    var jwtSettingsSection = builder.Configuration.GetSection(JwtSettings.SectionName);

    var secret = jwtSettingsSection["Secret"];
    var issuer = jwtSettingsSection["Issuer"];
    var audience = jwtSettingsSection["Audience"];

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = issuer,

                ValidateAudience = true,
                ValidAudience = audience,

                ValidateLifetime = true,

                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(secret!))
            };
        });

    builder.Services.AddAuthorization();

    // ==========================================
    // 4. CONFIGURACIÓN REDIS
    // ==========================================

    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = builder.Configuration
            .GetConnectionString("RedisConnection");

        options.InstanceName = "OmniReserve_";
    });

    // ==========================================
    // 5. CONFIGURACIÓN RATE LIMITING
    // ==========================================

    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

        // Política global
        options.AddFixedWindowLimiter("GlobalLimit", opt =>
        {
            opt.PermitLimit = 100;
            opt.Window = TimeSpan.FromMinutes(1);
            opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            opt.QueueLimit = 0;
        });

        // Política restrictiva para autenticación
        options.AddFixedWindowLimiter("AuthLimit", opt =>
        {
            opt.PermitLimit = 3;
            opt.Window = TimeSpan.FromSeconds(30);
            opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            opt.QueueLimit = 0;
        });
    });

    // ==========================================
    // 6. CONFIGURACIÓN SWAGGER
    // ==========================================

    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "OmniReserve API",
            Version = "v1",
            Description = "API del Hotel OmniReserve para la gestión de habitaciones y reservas."
        });

        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Description = "JWT Authorization header usando el esquema Bearer. Escribe 'Bearer' [espacio] y luego tu token.",
            Name = "Authorization",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.ApiKey,
            Scheme = "Bearer",
            BearerFormat = "JWT"
        });

        var xmlFilename = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";

        options.IncludeXmlComments(
            Path.Combine(AppContext.BaseDirectory, xmlFilename));

        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                new string[] { }
            }
        });
    });

    // ==========================================
    // 7. CONFIGURACIÓN HEALTH CHECKS
    // ==========================================

    var pgConnectionString = builder.Configuration
        .GetConnectionString("OmniReserveDb");

    var redisConnectionString = builder.Configuration
        .GetConnectionString("RedisConnection");

    builder.Services.AddHealthChecks()
        .AddNpgSql(
            connectionString: pgConnectionString,
            name: "OmniReserve_Postgres",
            tags: new[] { "database", "sql" })
        .AddRedis(
            redisConnectionString: redisConnectionString,
            name: "OmniReserve_Redis",
            tags: new[] { "cache", "redis" });

    // ==========================================
    // 8. CONSTRUCCIÓN DE LA APLICACIÓN
    // ==========================================

    var app = builder.Build();

    app.UseHttpsRedirection();

    app.UseRouting();

    // Rate Limiting
    app.UseRateLimiter();

    // Middleware global de excepciones
    app.UseMiddleware<OmniReserve.Api.Middlewares.GlobalExceptionHandlingMiddleware>();

    // Swagger
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    // Autenticación y autorización
    app.UseAuthentication();
    app.UseAuthorization();

    // Controladores
    app.MapControllers();

    // ==========================================
    // 9. ENDPOINT HEALTH CHECKS
    // ==========================================

    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
    });

    // ==========================================
    // 10. EJECUCIÓN DE LA APLICACIÓN
    // ==========================================

    Log.Information("OmniReserve está lista para recibir solicitudes.");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "La aplicación crasheó al arrancar.");
}
finally
{
    Log.CloseAndFlush();
}

// Necesario para las pruebas de integración
public partial class Program { }
