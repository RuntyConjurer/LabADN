using LabADN.Core.Infrastructure;
using Dapper;

namespace LabADN.Integracion.Services;

public class MuestrasService
{
    private readonly Db _db;
    public MuestrasService(Db db) => _db = db;

    public async Task<IEnumerable<MuestraDto>> PorOrden(int ordenId)
    {
        using var con = _db.Open();
        return await con.QueryAsync<MuestraDto>(
            "SELECT MuestraId, OrdenId, Tipo, CodigoBarra, FechaToma FROM lab.Muestra WHERE OrdenId=@ordenId ORDER BY MuestraId DESC",
            new { ordenId });
    }

    public async Task<int> Crear(MuestraDto m)
    {
        using var con = _db.Open();
        var id = await con.ExecuteScalarAsync<int>(
            @"INSERT INTO lab.Muestra(OrdenId,Tipo,CodigoBarra,FechaToma)
              VALUES(@OrdenId,@Tipo,@CodigoBarra,ISNULL(@FechaToma, SYSUTCDATETIME()));
              SELECT SCOPE_IDENTITY();",
            m);
        return id;
    }

    public async Task<bool> Borrar(int id)
    {
        using var con = _db.Open();
        var rows = await con.ExecuteAsync("DELETE FROM lab.Muestra WHERE MuestraId=@id", new { id });
        return rows > 0;
    }
}

public record MuestraDto(int? MuestraId, int OrdenId, string Tipo, string CodigoBarra, DateTime? FechaToma);

