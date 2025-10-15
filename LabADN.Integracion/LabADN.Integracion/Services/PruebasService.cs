using Dapper;
using LabADN.Core.Infrastructure;

namespace LabADN.Integracion.Services;

public class PruebasService
{
    private readonly Db _db;
    public PruebasService(Db db) => _db = db;

    public async Task<IEnumerable<PruebaDto>> Listar()
    {
        using var con = _db.Open();
        return await con.QueryAsync<PruebaDto>("lab.spPrueba_List", commandType: System.Data.CommandType.StoredProcedure);
    }
}

public record PruebaDto(int? PruebaId, string Codigo, string Nombre, string? Metodo, string? Unidad, string? RangoRef, decimal Precio, bool Activo);
