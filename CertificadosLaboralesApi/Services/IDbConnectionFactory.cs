using System.Data;
using Microsoft.Data.SqlClient;

namespace CertificadosLaboralesApi.Services;

public interface IDbConnectionFactory
{
    IDbConnection CreateConnection();
}

public class SqlConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Missing DefaultConnection string.");
    }

    public IDbConnection CreateConnection() => new SqlConnection(_connectionString);
}