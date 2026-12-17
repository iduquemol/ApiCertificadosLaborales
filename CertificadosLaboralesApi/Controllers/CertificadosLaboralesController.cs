using System.Data;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using CertificadosLaboralesApi.Models;
using CertificadosLaboralesApi.Services;
using Dapper;
using Microsoft.AspNetCore.Mvc;

namespace CertificadosLaboralesApi.Controllers
{
    [ApiController]
    [Route("api")]
    public class CertificadosLaboralesController : ControllerBase
    {
        private readonly IDbConnectionFactory _connectionFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<CertificadosLaboralesController> _logger;

        public CertificadosLaboralesController(
            IDbConnectionFactory connectionFactory,
            IConfiguration configuration,
            ILogger<CertificadosLaboralesController> logger)
        {
            _connectionFactory = connectionFactory;
            _configuration = configuration;
            _logger = logger;
        }

        [HttpPost("solicitar-certificados")]
        public async Task<IActionResult> SolicitarCertificados([FromBody] ValidarCertificadoRequest request)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.NumIde) ||
                string.IsNullOrWhiteSpace(request.CorreoElectronico))
            {
                return BadRequest(new
                {
                    error = true,
                    mensaje = "Debe ingresar su número de identificación y correo electrónico."
                });
            }

            try
            {
                string numIde = request.NumIde.Trim();
                string correoElectronico = request.CorreoElectronico.Trim();

                var parameters = new DynamicParameters();
                parameters.Add("@numIde", numIde, DbType.AnsiString, ParameterDirection.Input, 15);
                parameters.Add("@correoElectronico", correoElectronico, DbType.AnsiString, ParameterDirection.Input, 100);
                parameters.Add("@valido", dbType: DbType.Boolean, direction: ParameterDirection.Output);
                parameters.Add("@nombres", dbType: DbType.AnsiString, size: 100, direction: ParameterDirection.Output);

                using var connection = _connectionFactory.CreateConnection();
                await connection.ExecuteAsync(
                    "dbo.usr_itq_sp_valida_rhh",
                    parameters,
                    commandType: CommandType.StoredProcedure);

                bool valido = parameters.Get<bool?>("@valido") ?? false;
                string nombres = parameters.Get<string?>("@nombres")?.Trim() ?? string.Empty;

                if (!valido)
                {
                    _logger.LogWarning("Validación fallida para identificación {NumIde}", numIde);
                    return BadRequest(new
                    {
                        error = true,
                        mensaje = "No fue posible validar los datos ingresados. Verifique su identificación y correo electrónico."
                    });
                }

                byte[] tokenBytes = RandomNumberGenerator.GetBytes(32);
                string token = Convert.ToBase64String(tokenBytes)
                    .Replace("+", "-")
                    .Replace("/", "_")
                    .TrimEnd('=');

                string frontendUrl = _configuration["FrontendUrl"] ?? "http://localhost:5173";
                string enlace = $"{frontendUrl.TrimEnd('/')}/generar-certificados?token={Uri.EscapeDataString(token)}";

                await EnviarCorreo(correoElectronico, nombres, enlace);

                return Ok(new
                {
                    error = false,
                    mensaje = "Validación exitosa. Hemos enviado a tu correo el enlace para acceder a tus certificados laborales."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al validar empleado o enviar correo");
                return StatusCode(500, new
                {
                    error = true,
                    mensaje = $"Error interno: {ex.Message}"
                });
            }
        }

        private async Task EnviarCorreo(string destinoEmail, string nombres, string enlace)
        {
            string host = _configuration["Email:SmtpServer"] ?? string.Empty;
            int port = int.TryParse(_configuration["Email:SmtpPort"], out int p) ? p : 587;
            bool enableSsl = bool.TryParse(_configuration["Email:EnableSsl"], out bool ssl) ? ssl : true;
            string user = _configuration["Email:Username"] ?? string.Empty;
            string password = _configuration["Email:Password"] ?? string.Empty;
            string fromEmail = _configuration["Email:FromEmail"] ?? user;
            string? fromName = _configuration["Email:FromName"];

            if (string.IsNullOrWhiteSpace(host))
                throw new InvalidOperationException("Falta configurar Email:SmtpServer.");

            if (string.IsNullOrWhiteSpace(fromEmail))
                throw new InvalidOperationException("Falta configurar Email:Username o Email:FromEmail.");

            string nombreSeguro = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(nombres) ? "Colaborador" : nombres);
            string enlaceSeguro = WebUtility.HtmlEncode(enlace);

            using var client = new SmtpClient(host, port)
            {
                EnableSsl = enableSsl,
                Credentials = new NetworkCredential(user, password)
            };

            using var mail = new MailMessage
            {
                From = string.IsNullOrWhiteSpace(fromName)
                    ? new MailAddress(fromEmail)
                    : new MailAddress(fromEmail, fromName),
                Subject = "Acceso a tus certificados laborales",
                IsBodyHtml = true,
                Body = $@"
                    <p>Hola <strong>{nombreSeguro}</strong>,</p>
                    <p>Validamos tu información correctamente.</p>
                    <p>Ingresa al siguiente enlace para continuar:</p>
                    <p><a href=""{enlaceSeguro}"">{enlaceSeguro}</a></p>"
            };

            mail.To.Add(destinoEmail);
            await client.SendMailAsync(mail);
        }
    }
}