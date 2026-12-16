using CertificadosLaboralesApi.Models;
using CertificadosLaboralesApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace CertificadosLaboralesApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CertificadosLaboralesController : ControllerBase
{
    private readonly ICertificadoLaboralRepository _repository;

    public CertificadosLaboralesController(ICertificadoLaboralRepository repository)
    {
        _repository = repository;
    }

    [HttpGet("{documento}")]
    public async Task<ActionResult<CertificadoLaboralDto>> GetByDocumento(string documento)
    {
        if (string.IsNullOrWhiteSpace(documento))
        {
            return BadRequest("El documento es obligatorio.");
        }

        var resultado = await _repository.ObtenerPorDocumentoAsync(documento);
        if (resultado is null)
        {
            return NotFound();
        }

        return Ok(resultado);
    }
}