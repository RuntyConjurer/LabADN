using Dapper;
using LabADN.Core.Domain;
using LabADN.Core.Infrastructure;

namespace LabADN.Integracion.Services;

public class PacientesService
{
    private readonly Db _db;
    public PacientesService(Db db) => _db = db;

    public async Task<IEnumerable<Paciente>> Listar(string? filtro = null)
    {
        using var con = _db.Open();
        return await con.QueryAsync<Paciente>("lab.spPaciente_List", new { Filtro = filtro }, commandType: System.Data.CommandType.StoredProcedure);
    }

    public async Task<int> Crear(Paciente p)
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
        return param.Get<int>("@PacienteId");
    }
}
