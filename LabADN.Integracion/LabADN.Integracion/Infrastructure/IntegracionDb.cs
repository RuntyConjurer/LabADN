// LabADN.Integracion/Infrastructure/IntegracionDb.cs
using System.Data;
using Microsoft.Data.SqlClient;
using Dapper;

namespace LabADN.Integracion.Infrastructure;

public class IntegracionDb
{
    private readonly string _connectionString;

    public IntegracionDb(string connectionString)
    {
        _connectionString = connectionString;
    }

    public IDbConnection Open() => new SqlConnection(_connectionString);
}