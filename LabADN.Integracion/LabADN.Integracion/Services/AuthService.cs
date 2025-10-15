using LabADN.Core.Infrastructure;
using Dapper;

namespace LabADN.Integracion.Services;

public class AuthService
{
    private readonly Db _db;
    private readonly PasswordHasher _hasher;
    private readonly JwtService _jwt;

    public AuthService(Db db, PasswordHasher hasher, JwtService jwt)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
    }

    public async Task<int> SeedAdmin(string usuario, string password, string nombre)
    {
        using var con = _db.Open();
        var exists = await con.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM adm.Usuario WHERE Usuario=@u", new { u = usuario });
        if (exists == 0)
        {
            var (hash, salt) = _hasher.Hash(password);
            var userId = await con.ExecuteScalarAsync<int>(@"INSERT INTO adm.Usuario(Usuario,Nombre,Email,HashPassword,Salt,Activo) VALUES(@Usuario,@Nombre,NULL,@Hash,@Salt,1);  
               SELECT SCOPE_IDENTITY();", new { Usuario = usuario, Nombre = nombre, Hash = hash, Salt = salt });

            var rolId = await con.ExecuteScalarAsync<int>("SELECT RolId FROM adm.Rol WHERE Nombre='Admin'");
            await con.ExecuteAsync("INSERT INTO adm.UsuarioRol(UsuarioId, RolId) VALUES(@u,@r)", new { u = userId, r = rolId });
            return userId;
        }
        return 0;
    }

    public async Task<string?> Login(string usuario, string password)
    {
        using var con = _db.Open();
        var row = await con.QueryFirstOrDefaultAsync(
            @"SELECT TOP 1 u.UsuarioId, u.Usuario, u.Nombre, u.HashPassword, u.Salt, r.Nombre AS Rol  
             FROM adm.Usuario u  
             JOIN adm.UsuarioRol ur ON ur.UsuarioId = u.UsuarioId  
             JOIN adm.Rol r ON r.RolId = ur.RolId  
             WHERE u.Usuario=@Usuario AND u.Activo=1;",
            new { Usuario = usuario });

        if (row is null) return null;
        if (!_hasher.Verify(password, row.HashPassword, row.Salt)) return null;

        return _jwt.CreateToken((int)row.UsuarioId, (string)row.Usuario, (string)row.Rol, (string)row.Nombre);
    }
}
