using Dapper;
using LabADN.Core.Auth;
using LabADN.Core.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using LabADN.Core.NewFolder;

namespace LabADN.Core.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly Db _db;
    private readonly PasswordHasher _hasher;
    private readonly JwtService _jwt;
    private readonly ILogger<AuthController> _logger;

    public AuthController(Db db, PasswordHasher hasher, JwtService jwt, ILogger<AuthController> logger)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
        _logger = logger;
    }

    // Semilla del primer Admin (idempotente)
    [HttpPost("seed-admin")]
    public async Task<IActionResult> SeedAdmin(string usuario = "admin", string password = "Admin*123", string nombre = "Administrador")
    {
        _logger.LogInformation("🌱 [SEED] Iniciando seed-admin para: {Usuario}", usuario);

        using var con = _db.Open();
        var exists = await con.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM adm.Usuario WHERE Usuario=@u", new { u = usuario });

        if (exists == 0)
        {
            _logger.LogInformation("🔑 [SEED] Creando usuario admin...");

            var (hash, salt) = _hasher.Hash(password);

            // DEBUG: Mostrar hash y salt generados
            _logger.LogInformation("🔑 [SEED] Hash generado: {Hash}", BitConverter.ToString(hash));
            _logger.LogInformation("🔑 [SEED] Salt generado: {Salt}", BitConverter.ToString(salt));
            _logger.LogInformation("🔑 [SEED] Longitud Hash: {HashLen}, Longitud Salt: {SaltLen}",
                hash.Length, salt.Length);

            var userIdDecimal = await con.ExecuteScalarAsync<decimal>(@"
INSERT INTO adm.Usuario(Usuario,Nombre,Email,HashPassword,Salt,Activo)
VALUES(@Usuario,@Nombre,NULL,@Hash,@Salt,1);
SELECT SCOPE_IDENTITY();",
     new { Usuario = usuario, Nombre = nombre, Hash = hash, Salt = salt });

            int userId = (int)userIdDecimal;
            _logger.LogInformation("✅ [SEED] Usuario creado con ID: {UserId}", userId);

            // ✅ CORREGIDO: Usar 'Administrador' en lugar de 'Admin'
            var rolId = await con.ExecuteScalarAsync<int>("SELECT RolId FROM adm.Rol WHERE Nombre='Administrador'");

            _logger.LogInformation("🔍 [SEED] RolId encontrado: {RolId}", rolId);

            if (rolId == 0)
            {
                _logger.LogWarning("⚠️ [SEED] Rol 'Administrador' no encontrado, creándolo...");
                rolId = await con.ExecuteScalarAsync<int>(@"
INSERT INTO adm.Rol (Nombre) VALUES ('Administrador');
SELECT SCOPE_IDENTITY();");
                _logger.LogInformation("✅ [SEED] Rol creado con ID: {RolId}", rolId);
            }

            await con.ExecuteAsync("INSERT INTO adm.UsuarioRol(UsuarioId,RolId) VALUES(@u,@r)",
                new { u = userId, r = rolId });

            _logger.LogInformation("✅ [SEED] Usuario admin creado exitosamente");
        }
        else
        {
            _logger.LogInformation("ℹ️ [SEED] Usuario admin ya existe");
        }

        return Ok(new { ok = true });
    }

    [HttpPost("login")]
    public async Task<ActionResult<UserSession>> Login([FromBody] LoginRequest req)
    {
        _logger.LogInformation("🔐 [LOGIN] Intento de login para: {Usuario}", req.Usuario);

        using var con = _db.Open();

        var row = await con.QueryFirstOrDefaultAsync<userdto>(@"
SELECT TOP 1 u.UsuarioId, u.Usuario, u.Nombre, u.HashPassword, u.Salt,
       r.Nombre AS Rol
FROM adm.Usuario u
JOIN adm.UsuarioRol ur ON ur.UsuarioId = u.UsuarioId
JOIN adm.Rol r ON r.RolId = ur.RolId
WHERE u.Usuario=@Usuario AND u.Activo=1;",
            new { req.Usuario });

        // DEBUG: Usuario encontrado?
        if (row == null)
        {
            _logger.LogWarning("❌ [LOGIN] Usuario NO encontrado: {Usuario}", req.Usuario);
            return Unauthorized("Credenciales inválidas");
        }
        else
        {
            _logger.LogInformation("✅ [LOGIN] Usuario encontrado: {UsuarioId} - {Usuario}", row.UsuarioId, row.Usuario);
            _logger.LogInformation("🔍 [LOGIN] Rol del usuario: {Rol}", row.Rol);
            _logger.LogInformation("🔍 [LOGIN] Longitud Hash en BD: {HashLength}", row.HashPassword?.Length ?? 0);
            _logger.LogInformation("🔍 [LOGIN] Longitud Salt en BD: {SaltLength}", row.Salt?.Length ?? 0);

            // DEBUG: Mostrar primeros bytes del hash y salt
            if (row.HashPassword != null && row.HashPassword.Length > 0)
            {
                _logger.LogInformation("🔍 [LOGIN] Hash (primeros bytes): {HashPrefix}",
                    BitConverter.ToString(row.HashPassword.Take(16).ToArray()));
            }
            if (row.Salt != null && row.Salt.Length > 0)
            {
                _logger.LogInformation("🔍 [LOGIN] Salt (primeros bytes): {SaltPrefix}",
                    BitConverter.ToString(row.Salt.Take(16).ToArray()));
            }
        }

        // DEBUG: Verificación de contraseña
        _logger.LogInformation("🔑 [LOGIN] Verificando contraseña...");

        bool passwordValid = _hasher.Verify(req.Password, row.HashPassword, row.Salt);
        _logger.LogInformation("🔑 [LOGIN] ¿Contraseña válida? {PasswordValid}", passwordValid);

        if (!passwordValid)
        {
            _logger.LogWarning("❌ [LOGIN] Contraseña inválida para: {Usuario}", req.Usuario);

            // DEBUG adicional: Intentar ver qué está pasando
            try
            {
                // Generar un nuevo hash con la misma contraseña para comparar
                var (testHash, testSalt) = _hasher.Hash(req.Password);
                _logger.LogInformation("🔍 [LOGIN] Hash de prueba generado: {TestHash}",
                    BitConverter.ToString(testHash.Take(16).ToArray()));
                _logger.LogInformation("🔍 [LOGIN] ¿Hashes coinciden? {HashesMatch}",
                    testHash.SequenceEqual(row.HashPassword));
            }
            catch (Exception debugEx)
            {
                _logger.LogError(debugEx, "🔍 [LOGIN] Error en debug de hashing");
            }

            return Unauthorized("Credenciales inválidas");
        }

        _logger.LogInformation("✅ [LOGIN] Login exitoso para: {Usuario}", req.Usuario);

        string token = _jwt.CreateToken(row.UsuarioId, row.Usuario, row.Rol, row.Nombre);

        _logger.LogInformation("🔐 [LOGIN] Token JWT generado: {TokenLength} caracteres", token.Length);

        return new UserSession(row.UsuarioId, row.Usuario, row.Nombre, row.Rol, token);
    }
}