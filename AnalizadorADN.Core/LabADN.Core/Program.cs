using System.Text;
using Dapper;
using LabADN.Core.Auth;
using LabADN.Core.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ✅ AGREGAR LOGGING DETALLADO
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
builder.Logging.SetMinimumLevel(LogLevel.Debug);

// Dapper: mapear nombres con guiones bajos si los hubiera
DefaultTypeMap.MatchNamesWithUnderscores = true;

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowWebApp", policy =>
    {
        policy.WithOrigins("https://localhost:7206", "http://localhost:5259")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Servicios
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));
builder.Services.AddSingleton<JwtService>(sp =>
{
    var options = sp.GetRequiredService<IOptions<JwtSettings>>();
    return new JwtService(options);
});
builder.Services.AddSingleton<Db>();
builder.Services.AddSingleton<PasswordHasher>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Swagger con esquema de seguridad Bearer
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "LabADN.Core", Version = "v1" });

    var securityScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Escribe: Bearer {tu_token}",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Reference = new OpenApiReference
        {
            Type = ReferenceType.SecurityScheme,
            Id = "Bearer"
        }
    };

    c.AddSecurityDefinition("Bearer", securityScheme);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { securityScheme, Array.Empty<string>() }
    });
});

// Auth JWT
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()!;
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key));
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new()
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = key
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Read", p => p.RequireRole("Admin", "Empleado"));
    options.AddPolicy("Write", p => p.RequireRole("Admin"));
});

var app = builder.Build();

// ✅ AGREGAR MIDDLEWARE DE LOGGING MANUAL
app.Use(async (context, next) =>
{
    Console.WriteLine($"🔍 [HTTP] {DateTime.Now:HH:mm:ss} {context.Request.Method} {context.Request.Path}");
    await next();
});

app.UseCors("AllowWebApp");

Console.WriteLine($"🔑 [STARTUP] JWT Key loaded: {!string.IsNullOrEmpty(jwt.Key)}");

app.UseSwagger();
app.UseSwaggerUI();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// ✅ LOG INICIAL
Console.WriteLine("🚀 [STARTUP] LabADN Core API iniciado");
Console.WriteLine("📡 [STARTUP] Swagger disponible en: /swagger");
Console.WriteLine("🔐 [STARTUP] JWT Configurado");

app.Run();