using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace LabADN.Core.Infrastructure;

public class Db
{
    private readonly string _connStr;
    public Db(IConfiguration cfg) => _connStr = cfg.GetConnectionString("Default")!;
    public IDbConnection Open() => new SqlConnection(_connStr);
}
