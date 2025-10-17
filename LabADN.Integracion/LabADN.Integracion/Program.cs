using LabADN.Integracion.Services;
using LabADN.Integracion.Infrastructure;
using Microsoft.OpenApi.Models;
using System.Collections.Generic;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// 👇 CONFIGURACIÓN CORS ESPECÍFICA PARA TU WEB APP EN PUERTO 7206
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowWebApp",
        policy => policy
            .WithOrigins("http://localhost:7206", "https://localhost:7206")
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials());
});

// 👇 CONFIGURACIÓN DE AUTENTICACIÓN JWT
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = "LabADN",
            ValidAudience = "LabADN.Client",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("5f2b7d98e4c44c7f9a1e2c3b4d5e6f7089a0b1c2d3e4f5a6b7c8d9e0f1a2b3c4"))
        };

        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                Console.WriteLine($"🔐 [AUTH] Authentication failed: {context.Exception.Message}");
                return Task.CompletedTask;
            },
            OnTokenValidated = context =>
            {
                Console.WriteLine("🔐 [AUTH] Token validated successfully");
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// 👇 Habilitar Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "LabADN Integration API",
        Version = "v1",
        Description = "API de Integración para Sistema LabADN"
    });

    // ... (el resto de tu configuración Swagger permanece igual)
    options.DocInclusionPredicate((docName, apiDesc) =>
    {
        if (apiDesc.ActionDescriptor is Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor controllerActionDesc)
        {
            return controllerActionDesc.ControllerTypeInfo.Namespace == "LabADN.Integracion.Controllers";
        }
        return false;
    });
    options.CustomSchemaIds(type => type.FullName?.Replace("+", "."));

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = @"JWT Authorization header using the Bearer scheme. <br>
                      <b>Ejemplo:</b> <code>Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...</code>",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                },
                Scheme = "oauth2",
                Name = "Bearer",
                In = ParameterLocation.Header
            },
            new List<string>()
        }
    });
});

// 👇 CONFIGURACIÓN DAPPER para Integración
builder.Services.AddScoped<IntegracionDb>(provider =>
{
    var connectionString = builder.Configuration.GetConnectionString("IntegracionDb");
    return new IntegracionDb(connectionString);
});

// 👇 CONFIGURACIÓN HTTP CLIENT
var baseUrl = builder.Configuration["CoreApi:BaseUrl"] ?? "https://localhost:7259";
if (!baseUrl.EndsWith("/")) baseUrl += "/";

Console.WriteLine($"🔗 [CONFIG] Core API BaseUrl: {baseUrl}");

builder.Services.AddHttpClient("CoreApi", client =>
{
    client.BaseAddress = new Uri(baseUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("User-Agent", "LabADN-Integracion/1.0");
});

// ✅ REGISTRAR CoreApiService con HttpClientFactory
builder.Services.AddScoped<CoreApiService>(provider =>
{
    var httpClientFactory = provider.GetRequiredService<IHttpClientFactory>();
    var httpClient = httpClientFactory.CreateClient("CoreApi");
    var integracionDb = provider.GetRequiredService<IntegracionDb>();
    var logger = provider.GetRequiredService<ILogger<CoreApiService>>();

    Console.WriteLine($"🔗 [SERVICE] CoreApiService creado con BaseAddress: {httpClient.BaseAddress}");

    return new CoreApiService(httpClient, integracionDb, logger);
});

// 👇 CONTROLLERS
builder.Services.AddControllers();

var app = builder.Build();

// 👇 MIDDLEWARE EN ORDEN CORRECTO - CORS PRIMERO
app.UseCors("AllowWebApp"); // 👈 ESTO DEBE IR PRIMERO

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

app.UseHttpsRedirection();
app.MapControllers();

app.Urls.Add("https://localhost:7002");
app.Urls.Add("http://localhost:5002");

Console.WriteLine("🚀 Integración API ejecutándose en: https://localhost:7002");
Console.WriteLine("🌐 Web App esperada en: http://localhost:7206");
Console.WriteLine("🔐 CORS configurado para permitir conexiones desde la web app");
Console.WriteLine("📚 Swagger disponible en: https://localhost:7002/swagger");

app.Run();