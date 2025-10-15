using System.Data;
using Dapper;
using LabADN.Core.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LabADN.Core.Controllers;

public record ResultadoDto(
    int? ResultadoId,
    int OrdenDetalleId,
    string? Valor,
    string? Observacion,
    int? ValidadoPor
);

[ApiController]
[Route("api/[controller]")]
public class ResultadosController : ControllerBase
{
    private readonly Db _db;
    public ResultadosController(Db db) => _db = db;

    /// <summary>
    /// Crear o actualizar el resultado de un OrdenDetalle.
    /// Coincide con tu tabla (Valor VARCHAR(80), Observacion VARCHAR(300)).
    /// </summary>
    [HttpPost]
    [Authorize(Policy = "Write")]
    public async Task<ActionResult<int>> Upsert([FromBody] ResultadoDto r)
    {
        try
        {
            // Abre conexión SQL Server
            using var con = (SqlConnection)_db.Open();
            if (con.State != ConnectionState.Open)
                await con.OpenAsync();

            using var cmd = con.CreateCommand();
            cmd.CommandText = "lab.spResultado_Upsert";
            cmd.CommandType = CommandType.StoredProcedure;

            // ResultadoId (input-output)
            var pResultadoId = new SqlParameter("@ResultadoId", SqlDbType.Int)
            {
                Direction = ParameterDirection.InputOutput,
                Value = (object?)r.ResultadoId ?? DBNull.Value
            };
            cmd.Parameters.Add(pResultadoId);

            // OrdenDetalleId
            cmd.Parameters.Add(new SqlParameter("@OrdenDetalleId", SqlDbType.Int)
            {
                Value = r.OrdenDetalleId
            });

            // Normaliza: "" -> NULL
            var valor = string.IsNullOrWhiteSpace(r.Valor) ? null : r.Valor;
            var obs = string.IsNullOrWhiteSpace(r.Observacion) ? null : r.Observacion;

            // Valor VARCHAR(80)
            cmd.Parameters.Add(new SqlParameter("@Valor", SqlDbType.VarChar, 80)
            {
                Value = (object?)valor ?? DBNull.Value
            });

            // Observacion VARCHAR(300)
            cmd.Parameters.Add(new SqlParameter("@Observacion", SqlDbType.VarChar, 300)
            {
                Value = (object?)obs ?? DBNull.Value
            });

            // ValidadoPor (nullable)
            cmd.Parameters.Add(new SqlParameter("@ValidadoPor", SqlDbType.Int)
            {
                Value = (object?)r.ValidadoPor ?? DBNull.Value
            });

            await cmd.ExecuteNonQueryAsync();

            var id = pResultadoId.Value is DBNull ? 0 : Convert.ToInt32(pResultadoId.Value);
            return Ok(id);
        }
        catch (Exception ex)
        {
            // mensaje legible para la UI
            return BadRequest($"No se pudo guardar el resultado: {ex.Message}");
        }
    }

    /// <summary>
    /// Lista los items (OrdenDetalle) de una orden con sus resultados (si existen).
    /// </summary>
    [HttpGet("por-orden/{ordenId:int}")]
    [Authorize(Policy = "Read")]
    public async Task<IActionResult> ListarPorOrden(int ordenId)
    {
        using var con = _db.Open();
        if (con.State != ConnectionState.Open)
            con.Open();

        var sql = @"
SELECT
    r.ResultadoId,
    od.OrdenDetalleId,
    r.Valor,
    r.Observacion,
    r.ValidadoPor,
    r.FechaValida,
    od.PruebaId,
    pr.Codigo,
    pr.Nombre
FROM lab.OrdenDetalle od
JOIN lab.Prueba pr        ON pr.PruebaId = od.PruebaId
LEFT JOIN lab.Resultado r ON r.OrdenDetalleId = od.OrdenDetalleId
WHERE od.OrdenId = @ordenId
ORDER BY od.OrdenDetalleId;";

        var data = await con.QueryAsync(sql, new { ordenId });
        return Ok(data);
    }
}
