using System.Text;
using Dapper;
using LabADN.Core.Auth;
using LabADN.Core.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models; // ⬅️ necesario para configurar seguridad en Swagger

var builder = WebApplication.CreateBuilder(args);

// Dapper: mapear nombres con guiones bajos si los hubiera
DefaultTypeMap.MatchNamesWithUnderscores = true;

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



// Swagger con esquema de seguridad Bearer (para botón Authorize)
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
    // Lectura: Admin o Empleado
    options.AddPolicy("Read", p => p.RequireRole("Admin", "Empleado"));
    // Escritura: solo Admin
    options.AddPolicy("Write", p => p.RequireRole("Admin"));
});

var app = builder.Build();
Console.WriteLine(builder.Configuration.GetSection("Jwt").Get<JwtSettings>()?.Key);

app.UseSwagger();
app.UseSwaggerUI();

app.UseDefaultFiles();   // sirve wwwroot/index.html si existe
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
