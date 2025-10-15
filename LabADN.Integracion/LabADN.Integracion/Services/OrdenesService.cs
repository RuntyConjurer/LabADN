using System.Data;
using Dapper;
using LabADN.Core.Infrastructure;

namespace LabADN.Integracion.Services;

public class OrdenesService
{
    private readonly Db _db;
    public OrdenesService(Db db) => _db = db;

    public async Task<int> CrearOrden(OrdenCrearRequest req)
    {
        using var con = _db.Open();
        var tvp = new DataTable();
        tvp.Columns.Add("PruebaId", typeof(int));
        tvp.Columns.Add("Precio", typeof(decimal));
        foreach (var it in req.Items) tvp.Rows.Add(it.PruebaId, it.Precio);

        var dp = new DynamicParameters();
        dp.Add("@OrdenId", dbType: DbType.Int32, direction: ParameterDirection.InputOutput);
        dp.Add("@PacienteId", req.PacienteId);
        dp.Add("@UsuarioId", req.UsuarioId);
        dp.Add("@Items", tvp.AsTableValuedParameter("labtype_OrdenItem"));

        await con.ExecuteAsync("lab.spOrden_Crear", dp, commandType: CommandType.StoredProcedure);
        return dp.Get<int>("@OrdenId");
    }
}

public record OrdenItemDto(int PruebaId, decimal Precio);
public record OrdenCrearRequest(int PacienteId, int UsuarioId, List<OrdenItemDto> Items);
