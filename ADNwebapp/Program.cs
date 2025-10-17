using LabADN.Integracion.Infrastructure;
using LabADN.Integracion.Services;

var builder = WebApplication.CreateBuilder(args);

// 1️⃣ Configurar HttpClient para llamar a la Integration API
builder.Services.AddHttpClient("IntegrationApi", client =>
{
    client.BaseAddress = new Uri("https://localhost:7002/"); // URL de tu Integration API
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("User-Agent", "LabADN-Frontend/1.0");
});

// 2️⃣ Registrar servicios necesarios para el frontend
builder.Services.AddScoped<CoreApiService>(); // Si lo necesitas para lógica adicional

// 3️⃣ Configurar CORS para permitir requests del frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend",
        policy => policy
            .WithOrigins("https://localhost:7002", "http://localhost:5002") // URLs de Integration API
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials());
});

// 4️⃣ Configurar MVC para el frontend
builder.Services
    .AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = null; // PascalCase
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
    });

builder.Services.AddScoped<IntegracionDb>(provider =>
{
    var connectionString = builder.Configuration.GetConnectionString("IntegracionDb");
    if (string.IsNullOrEmpty(connectionString))
    {
        // Fallback si no hay connection string configurado
        connectionString = "Server=localhost;Database=LabADN;Trusted_Connection=true;TrustServerCertificate=true;";
    }
    return new IntegracionDb(connectionString);
});

// 5️⃣ Configurar sesión (para guardar token JWT)
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

// 6️⃣ Configurar autenticación (si usas Identity en el frontend)
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = "Cookies";
    options.DefaultChallengeScheme = "Cookies";
})
.AddCookie("Cookies", options =>
{
    options.LoginPath = "/Auth/Login";
    options.AccessDeniedPath = "/Auth/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
});

var app = builder.Build();

// 7️⃣ Configurar el pipeline HTTP
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// 8️⃣ IMPORTANTE: Usar CORS antes de Auth
app.UseCors("AllowFrontend");

app.UseAuthentication();
app.UseAuthorization();
app.UseSession();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();