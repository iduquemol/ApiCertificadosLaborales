using CertificadosLaboralesApi.Models;

namespace CertificadosLaboralesApi.Services;

public interface ICertificadoLaboralRepository
{
    Task<CertificadoLaboralDto?> ObtenerPorDocumentoAsync(string documento);
}

public class CertificadoLaboralRepository : ICertificadoLaboralRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public CertificadoLaboralRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public Task<CertificadoLaboralDto?> ObtenerPorDocumentoAsync(string documento)
    {
        // Ejemplo de ensayo sin BD real; más adelante aquí iría tu consulta o SP con Dapper usando _connectionFactory.CreateConnection()
        if (string.IsNullOrWhiteSpace(documento))
        {
            return Task.FromResult<CertificadoLaboralDto?>(null);
        }

        var certificado = new CertificadoLaboralDto
        {
            Documento = documento.Trim(),
            NombreEmpleado = "Empleado de Prueba",
            Cargo = "Analista",
            FechaIngreso = new DateTime(2024, 1, 15),
            TipoContrato = "Término indefinido",
            Estado = "Activo"
        };

        return Task.FromResult<CertificadoLaboralDto?>(certificado);
    }
}