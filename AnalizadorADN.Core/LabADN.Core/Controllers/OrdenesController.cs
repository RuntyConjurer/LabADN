using System.Data;
using Dapper;
using LabADN.Core.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LabADN.Core.Controllers;

public record OrdenItemDto(int PruebaId, decimal Precio);
public record OrdenCrearRequest(int PacienteId, int UsuarioId, List<OrdenItemDto> Items);
public record OrdenEstadoDto(string Estado);

[ApiController]
[Route("api/[controller]")]
public class OrdenesController : ControllerBase
{
    private readonly Db _db;
    public OrdenesController(Db db) => _db = db;

    /// <summary>
    /// Crea una orden con sus items (usa TVP labtype_OrdenItem).
    /// El SP lab.spOrden_Crear debe establecer Estado (p. ej. 'Pendiente').
    /// </summary>
    [HttpPost]
    [Authorize(Policy = "Write")]
    public async Task<ActionResult<int>> Crear([FromBody] OrdenCrearRequest req)
    {
        if (req is null) return BadRequest("Cuerpo vacío.");
        if (req.PacienteId <= 0) return BadRequest("PacienteId inválido.");
        if (req.UsuarioId <= 0) return BadRequest("UsuarioId inválido.");
        if (req.Items is null || req.Items.Count == 0) return BadRequest("Debes incluir al menos un item.");
        if (req.Items.Any(i => i.PruebaId <= 0 || i.Precio < 0))
            return BadRequest("Items inválidos (PruebaId>0 y Precio>=0).");

        using var con = _db.Open();

 
        var tvp = new DataTable();
        tvp.Columns.Add("PruebaId", typeof(int));
        tvp.Columns.Add("Precio", typeof(decimal));
        foreach (var it in req.Items)
            tvp.Rows.Add(it.PruebaId, it.Precio);

        var dp = new DynamicParameters();
        dp.Add("@OrdenId", dbType: DbType.Int32, direction: ParameterDirection.InputOutput);
        dp.Add("@PacienteId", req.PacienteId);
        dp.Add("@UsuarioId", req.UsuarioId);
        dp.Add("@Items", tvp.AsTableValuedParameter("labtype_OrdenItem"));

        await con.ExecuteAsync("lab.spOrden_Crear", dp, commandType: CommandType.StoredProcedure);

        int id = dp.Get<int>("@OrdenId");

        return CreatedAtAction(nameof(Get), new { id }, id);
    }


    [HttpGet("{id:int}")]
    [Authorize(Policy = "Read")]
    public async Task<IActionResult> Get(int id)
    {
        if (id <= 0) return BadRequest("Id inválido.");

        using var con = _db.Open();
        using var multi = await con.QueryMultipleAsync(
            "lab.spOrden_Get",
            new { OrdenId = id },
            commandType: CommandType.StoredProcedure);

        var orden = await multi.ReadFirstOrDefaultAsync();
        if (orden is null) return NotFound();

        var detalles = (await multi.ReadAsync()).ToList();
        return Ok(new { orden, detalles });
    }

    /// <summary>
    /// Actualiza el Estado de la orden (opcional pero útil para la UI).
    /// Asegúrate de tener un SP o UPDATE directo que cambie Estado en lab.Orden.
    /// </summary>
    [HttpPut("{id:int}/estado")]
    [Authorize(Policy = "Write")]
    public async Task<IActionResult> CambiarEstado(int id, [FromBody] OrdenEstadoDto dto)
    {
        if (id <= 0) return BadRequest("Id inválido.");
        if (dto is null || string.IsNullOrWhiteSpace(dto.Estado))
            return BadRequest("Estado requerido.");

        using var con = _db.Open();

        // Si tienes un SP, úsalo. Si no, este UPDATE directo funciona:
        var filas = await con.ExecuteAsync(
            @"UPDATE lab.Orden SET Estado = @Estado WHERE OrdenId = @Id;",
            new { Estado = dto.Estado.Trim(), Id = id });

        if (filas == 0) return NotFound();
        return NoContent();
    }
}
