namespace CertificadosLaboralesApi.Models;

public class CertificadoLaboralDto
{
    public string Documento { get; set; } = string.Empty;
    public string NombreEmpleado { get; set; } = string.Empty;
    public string Cargo { get; set; } = string.Empty;
    public DateTime FechaIngreso { get; set; }
    public string TipoContrato { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
}