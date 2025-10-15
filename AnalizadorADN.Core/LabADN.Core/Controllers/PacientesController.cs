using Dapper;
using LabADN.Core.Domain;
using LabADN.Core.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LabADN.Core.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PacientesController : ControllerBase
{
    private readonly Db _db;
    public PacientesController(Db db) => _db = db;

    [HttpGet]
    [Authorize(Policy = "Read")]
    public async Task<IEnumerable<Paciente>> List([FromQuery] string? filtro = null)
    {
        using var con = _db.Open();
        return await con.QueryAsync<Paciente>(
            "lab.spPaciente_List",
            new { Filtro = filtro },
            commandType: System.Data.CommandType.StoredProcedure);
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = "Read")]
    public async Task<ActionResult<Paciente>> Get(int id)
    {
        using var con = _db.Open();
        var p = await con.QueryFirstOrDefaultAsync<Paciente>(
            "lab.spPaciente_Get",
            new { PacienteId = id },
            commandType: System.Data.CommandType.StoredProcedure);
        return p is null ? NotFound() : p;
    }

    [HttpPost]
    [Authorize(Policy = "Write")]
    public async Task<ActionResult<int>> Create([FromBody] Paciente p)
    {
        using var con = _db.Open();
        var param = new DynamicParameters();
        param.Add("@PacienteId", dbType: System.Data.DbType.Int32, direction: System.Data.ParameterDirection.InputOutput);
        param.Add("@Cedula", p.Cedula);
        param.Add("@Nombres", p.Nombres);
        param.Add("@Apellidos", p.Apellidos);
        param.Add("@Sexo", p.Sexo);
        param.Add("@FechaNac", p.FechaNac);
        param.Add("@Telefono", p.Telefono);
        param.Add("@Email", p.Email);
        param.Add("@Direccion", p.Direccion);
        param.Add("@Activo", p.Activo);

        await con.ExecuteAsync("lab.spPaciente_Upsert", param, commandType: System.Data.CommandType.StoredProcedure);
        int id = param.Get<int>("@PacienteId");
        return CreatedAtAction(nameof(Get), new { id }, id);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "Write")]
    public async Task<IActionResult> Update(int id, [FromBody] Paciente p)
    {
        using var con = _db.Open();
        var param = new DynamicParameters();
        param.Add("@PacienteId", id, direction: System.Data.ParameterDirection.InputOutput);
        param.Add("@Cedula", p.Cedula);
        param.Add("@Nombres", p.Nombres);
        param.Add("@Apellidos", p.Apellidos);
        param.Add("@Sexo", p.Sexo);
        param.Add("@FechaNac", p.FechaNac);
        param.Add("@Telefono", p.Telefono);
        param.Add("@Email", p.Email);
        param.Add("@Direccion", p.Direccion);
        param.Add("@Activo", p.Activo);

        await con.ExecuteAsync("lab.spPaciente_Upsert", param, commandType: System.Data.CommandType.StoredProcedure);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "Write")]
    public async Task<IActionResult> Delete(int id)
    {
        using var con = _db.Open();
        await con.ExecuteAsync("lab.spPaciente_Delete", new { PacienteId = id }, commandType: System.Data.CommandType.StoredProcedure);
        return NoContent();
    }
}
