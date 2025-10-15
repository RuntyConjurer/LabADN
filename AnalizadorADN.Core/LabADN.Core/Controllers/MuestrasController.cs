using Dapper;
using LabADN.Core.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LabADN.Core.Controllers;

public record MuestraDto(int? MuestraId, int OrdenId, string Tipo, string CodigoBarra, DateTime? FechaToma);

[ApiController]
[Route("api/[controller]")]
public class MuestrasController : ControllerBase
{
    private readonly Db _db;
    public MuestrasController(Db db) => _db = db;

    [HttpGet("por-orden/{ordenId:int}")]
    [Authorize(Policy = "Read")]
    public async Task<IEnumerable<MuestraDto>> PorOrden(int ordenId)
    {
        using var con = _db.Open();
        return await con.QueryAsync<MuestraDto>(
            "SELECT MuestraId, OrdenId, Tipo, CodigoBarra, FechaToma FROM lab.Muestra WHERE OrdenId=@ordenId ORDER BY MuestraId DESC",
            new { ordenId });
    }

    [HttpPost]
    [Authorize(Policy = "Write")]
    public async Task<ActionResult<int>> Crear([FromBody] MuestraDto m)
    {
        using var con = _db.Open();
        var id = await con.ExecuteScalarAsync<int>(
            @"INSERT INTO lab.Muestra(OrdenId,Tipo,CodigoBarra,FechaToma)
              VALUES(@OrdenId,@Tipo,@CodigoBarra,ISNULL(@FechaToma, SYSUTCDATETIME()));
              SELECT SCOPE_IDENTITY();", m);
        return Ok(id);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "Write")]
    public async Task<IActionResult> Borrar(int id)
    {
        using var con = _db.Open();
        await con.ExecuteAsync("DELETE FROM lab.Muestra WHERE MuestraId=@id", new { id });
        return NoContent();
    }
}
