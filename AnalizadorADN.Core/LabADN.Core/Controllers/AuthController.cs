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
    public AuthController(Db db, PasswordHasher hasher, JwtService jwt)
    { _db = db; _hasher = hasher; _jwt = jwt; }

    // Semilla del primer Admin (idempotente)
    [HttpPost("seed-admin")]
    public async Task<IActionResult> SeedAdmin(string usuario = "admin", string password = "Admin*123", string nombre = "Administrador")
    {
        using var con = _db.Open();
        var exists = await con.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM adm.Usuario WHERE Usuario=@u", new { u = usuario });

        if (exists == 0)
        {
            var (hash, salt) = _hasher.Hash(password);
            var userIdDecimal = await con.ExecuteScalarAsync<decimal>(@"
INSERT INTO adm.Usuario(Usuario,Nombre,Email,HashPassword,Salt,Activo)
VALUES(@Usuario,@Nombre,NULL,@Hash,@Salt,1);
SELECT SCOPE_IDENTITY();",
     new { Usuario = usuario, Nombre = nombre, Hash = hash, Salt = salt });

            int userId = (int)userIdDecimal;


            var rolId = await con.ExecuteScalarAsync<int>("SELECT RolId FROM adm.Rol WHERE Nombre='Admin'");
            await con.ExecuteAsync("INSERT INTO adm.UsuarioRol(UsuarioId,RolId) VALUES(@u,@r)", new { u = userId, r = rolId });
        }

        return Ok(new { ok = true });
    }

    [HttpPost("login")]
    public async Task<ActionResult<UserSession>> Login([FromBody] LoginRequest req)
    {
        using var con = _db.Open();
        var row = await con.QueryFirstOrDefaultAsync<userdto>(@"
SELECT TOP 1 u.UsuarioId, u.Usuario, u.Nombre, u.HashPassword, u.Salt,
       r.Nombre AS Rol
FROM adm.Usuario u
JOIN adm.UsuarioRol ur ON ur.UsuarioId = u.UsuarioId
JOIN adm.Rol r ON r.RolId = ur.RolId
WHERE u.Usuario=@Usuario AND u.Activo=1;",
            new { req.Usuario });

        if (row == null) return Unauthorized();

        if (!_hasher.Verify(req.Password, row.HashPassword, row.Salt)) return Unauthorized();

        string token = _jwt.CreateToken(row.UsuarioId, row.Usuario, row.Rol, row.Nombre);
        return new UserSession(row.UsuarioId, row.Usuario, row.Nombre, row.Rol, token);
    }


}

