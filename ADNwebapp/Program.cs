using LabADN.Core.Auth;
using LabADN.Core.Controllers;
using LabADN.Core.Infrastructure; // para la clase Db
using LabADN.Integracion.Services;

var builder = WebApplication.CreateBuilder(args);

// 1️⃣ Registrar controladores (incluyendo los de LabADN.Core)
builder.Services
    .AddControllersWithViews()
    .AddApplicationPart(typeof(AuthController).Assembly)
    .AddControllersAsServices();

// 2️⃣ Registrar tu clase Db (la fábrica de conexiones)
builder.Services.AddScoped<Db>();

// 3️⃣ Registrar los servicios con ciclo de vida Scoped (correcto para web)
builder.Services.AddScoped<PacientesService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<MuestrasService>();
builder.Services.AddScoped<OrdenesService>();
builder.Services.AddScoped<PruebasService>();
              // tu clase Db
builder.Services.AddSingleton<PasswordHasher>();
builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("Jwt"));// para hash de passwords
builder.Services.AddSingleton<JwtService>();

// 4️⃣ (Opcional) agregar sesiones o autenticación si las usas
builder.Services.AddSession();
builder.Services.AddAuthentication();

var app = builder.Build();

// 5️⃣ Configurar el pipeline HTTP
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseSession();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
