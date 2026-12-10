using System.Text;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using OmniReserve.Infrastructure.Security;
using Microsoft.Extensions.Caching.Distributed; // No olvidar este using implícito
using HealthChecks.UI.Client; // Requerido para UIResponseWriter


var builder = WebApplication.CreateBuilder(args);

// #1. Agregar el servicio generador de Swagger (DI)
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Llama a los métodos de extensión para inyectar las dependencias de otras capas
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// #1. Extraer la configuración usando el nombre de la sección
var jwtSettingsSection = builder.Configuration.GetSection(JwtSettings.SectionName);
var secret = jwtSettingsSection["Secret"];
var issuer = jwtSettingsSection["Issuer"];
var audience = jwtSettingsSection["Audience"];



// 2. Configurar el Middleware de Autenticación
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
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret!))
        };
    });

builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("RedisConnection");
    // Opcional: prefijo para las llaves, muy útil si varios microservicios usan el mismo Redis
    options.InstanceName = "OmniReserve_"; 
});

// Se asume Authorization configurado (generalmente por defecto o explícito)
builder.Services.AddAuthorization();

builder.Services.AddRateLimiter(options =>
{
    // Devolver un HTTP 429 cuando el usuario choca con el límite
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Crear la política global
    options.AddFixedWindowLimiter("GlobalLimit", opt =>
    {
        opt.PermitLimit = 100;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 0; // Se rechaza inmediatamente el excedente
    });

    // NUEVA Política Restrictiva (Día 21 Tarea)
    options.AddFixedWindowLimiter("AuthLimit", opt =>
    {
        opt.PermitLimit = 3; // Límite brutal: 3 intentos
        opt.Window = TimeSpan.FromSeconds(30); // Cada 30 segundos
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 0; // Rechazo absoluto inmediato
    });
});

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
        Description = "JWT Authorization header usando el esquema Bearer. \r\n\r\n Escribe 'Bearer' [espacio] y luego tu token.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    var xmlFilename = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFilename));
    // #1. Agregar la Definición de Seguridad (El botón en la UI)
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Ingrese 'Bearer' [espacio] y luego su token válido.\r\n\r\nEjemplo: \"Bearer eyJhbGciOiJIUzI1Ni...\""
    });

    // #2. Aplicar el Requisito Globalmente a todos los endpoints
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer" // Este ID debe coincidir exactamente con el nombre de AddSecurityDefinition
                }
            },
            new string[] {} // Sin requerimientos de scopes (OAuth2), arreglo vacío está bien
        }
    });
});

// 1. Obtener las cadenas de conexión (definidas en los Días 10 y 20)
var pgConnectionString = builder.Configuration.GetConnectionString("OmniReserveDb");
var redisConnectionString = builder.Configuration.GetConnectionString("RedisConnection"); // Asumiendo que existe

// #2. Configurar el pipeline de Health Checks
builder.Services.AddHealthChecks()
    .AddNpgSql(
        connectionString: pgConnectionString, 
        name: "OmniReserve_Postgres", 
        tags: new[] { "database", "sql" })
    .AddRedis(
        redisConnectionString: redisConnectionString,
        name: "OmniReserve_Redis",
        tags: new[] { "cache", "redis" });

var app = builder.Build();

app.UseHttpsRedirection();
app.UseRouting();

app.UseRateLimiter();

// Interceptar Excepciones lo antes posible en el pipeline
app.UseMiddleware<OmniReserve.Api.Middlewares.GlobalExceptionHandlingMiddleware>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication(); // <-- SIEMPRE PRIMERO
app.UseAuthorization(); // <-- DESPUÉS
app.MapControllers();

public partial class Program { }

// #3. Mapear el endpoint de salida JSON
app.MapHealthChecks("/health", new HealthCheckOptions
{
    // Reemplaza la salida de texto plano con un documento JSON detallado
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.Run();
