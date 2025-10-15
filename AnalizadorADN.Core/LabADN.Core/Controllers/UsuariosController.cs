using Dapper;
using LabADN.Core.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LabADN.Core.Controllers;

public record UsuarioCrearDto(string Usuario, string Nombre, string Password, string Rol); // Rol: Admin | Empleado

[ApiController]
[Route("api/[controller]")]
public class UsuariosController : ControllerBase
{
    private readonly Db _db;
    private readonly PasswordHasher _hasher;
    public UsuariosController(Db db, PasswordHasher hasher) { _db = db; _hasher = hasher; }

    [HttpPost]
    [Authorize(Policy = "Write")] // solo Admin
    public async Task<IActionResult> Crear([FromBody] UsuarioCrearDto u)
    {
        using var con = _db.Open();

        var exists = await con.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM adm.Usuario WHERE Usuario=@Usuario", new { u.Usuario });
        if (exists > 0) return Conflict("Usuario ya existe");

        var (hash, salt) = _hasher.Hash(u.Password);
        var userId = await con.ExecuteScalarAsync<int>(@"
INSERT INTO adm.Usuario(Usuario,Nombre,Email,HashPassword,Salt,Activo)
VALUES(@Usuario,@Nombre,NULL,@Hash,@Salt,1);
SELECT SCOPE_IDENTITY();", new { u.Usuario, u.Nombre, Hash = hash, Salt = salt });

        var rolId = await con.ExecuteScalarAsync<int>("SELECT RolId FROM adm.Rol WHERE Nombre=@Nombre", new { Nombre = u.Rol });
        await con.ExecuteAsync("INSERT INTO adm.UsuarioRol(UsuarioId,RolId) VALUES(@userId,@rolId)", new { userId, rolId });

        return Ok(new { userId });
    }
}
