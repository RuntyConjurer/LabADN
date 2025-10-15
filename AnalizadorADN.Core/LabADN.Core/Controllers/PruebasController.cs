using Dapper;
using LabADN.Core.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LabADN.Core.Controllers;

public record PruebaDto(int? PruebaId, string Codigo, string Nombre, string? Metodo, string? Unidad, string? RangoRef, decimal Precio, bool Activo);

[ApiController]
[Route("api/[controller]")]
public class PruebasController : ControllerBase
{
    private readonly Db _db;
    public PruebasController(Db db) => _db = db;

    [HttpGet]
    [Authorize(Policy = "Read")]
    public async Task<IEnumerable<PruebaDto>> List()
    {
        using var con = _db.Open();
        return await con.QueryAsync<PruebaDto>("lab.spPrueba_List", commandType: System.Data.CommandType.StoredProcedure);
    }

    [HttpPost]
    [Authorize(Policy = "Write")]
    public async Task<ActionResult<int>> Create([FromBody] PruebaDto p)
    {
        using var con = _db.Open();
        var dp = new DynamicParameters();
        dp.Add("@PruebaId", dbType: System.Data.DbType.Int32, direction: System.Data.ParameterDirection.InputOutput);
        dp.Add("@Codigo", p.Codigo); dp.Add("@Nombre", p.Nombre);
        dp.Add("@Metodo", p.Metodo); dp.Add("@Unidad", p.Unidad);
        dp.Add("@RangoRef", p.RangoRef); dp.Add("@Precio", p.Precio);
        dp.Add("@Activo", p.Activo);
        await con.ExecuteAsync("lab.spPrueba_Upsert", dp, commandType: System.Data.CommandType.StoredProcedure);
        int id = dp.Get<int>("@PruebaId");
        return CreatedAtAction(nameof(Get), new { id }, id);
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = "Read")]
    public async Task<ActionResult<PruebaDto>> Get(int id)
    {
        using var con = _db.Open();
        var row = await con.QueryFirstOrDefaultAsync<PruebaDto>(
            "SELECT PruebaId, Codigo, Nombre, Metodo, Unidad, RangoRef, Precio, Activo FROM lab.Prueba WHERE PruebaId=@id", new { id });
        return row is null ? NotFound() : row;
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "Write")]
    public async Task<IActionResult> Update(int id, [FromBody] PruebaDto p)
    {
        using var con = _db.Open();
        var dp = new DynamicParameters();
        dp.Add("@PruebaId", id, direction: System.Data.ParameterDirection.InputOutput);
        dp.Add("@Codigo", p.Codigo); dp.Add("@Nombre", p.Nombre);
        dp.Add("@Metodo", p.Metodo); dp.Add("@Unidad", p.Unidad);
        dp.Add("@RangoRef", p.RangoRef); dp.Add("@Precio", p.Precio);
        dp.Add("@Activo", p.Activo);
        await con.ExecuteAsync("lab.spPrueba_Upsert", dp, commandType: System.Data.CommandType.StoredProcedure);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "Write")]
    public async Task<IActionResult> Delete(int id)
    {
        using var con = _db.Open();
        await con.ExecuteAsync("lab.spPrueba_Delete", new { PruebaId = id }, commandType: System.Data.CommandType.StoredProcedure);
        return NoContent();
    }
}
