using Microsoft.AspNetCore.Mvc;
using LabADN.Integracion.Services;
using LabADN.Integracion.Models;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;

namespace LabADN.Integracion.Controllers;

[ApiController]
[Route("api/integration/[controller]")]
public class UsuariosIntegrationController : ControllerBase
{
    private readonly CoreApiService _coreApi;
    private readonly ILogger<UsuariosIntegrationController> _logger;
    private readonly HttpClient _httpClient; // 👈 FALTABA ESTE

    public UsuariosIntegrationController(CoreApiService coreApi,
                                       ILogger<UsuariosIntegrationController> logger,
                                       IHttpClientFactory httpClientFactory) // 👈 FALTABA ESTE PARÁMETRO
    {
        _coreApi = coreApi;
        _logger = logger;
        _httpClient = httpClientFactory.CreateClient("CoreApi"); // 👈 FALTABA ESTO
    }

    [HttpPost]
    [Authorize] // 👈 AGREGAR AUTHORIZE
    public async Task<ActionResult> Crear([FromBody] IntegrationUsuarioCrearDto usuario)
    {
        _logger.LogInformation("👤 [USUARIOS] Creando usuario: {Usuario}", usuario.Usuario);

        try
        {
            // ✅ OBTENER TOKEN del request actual
            var token = GetTokenFromRequest();
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("🚫 [USUARIOS] No se encontró token JWT en el request");
                return Unauthorized("Token de autenticación no encontrado");
            }

            _logger.LogInformation("🔐 [USUARIOS] Token JWT encontrado, llamando al Core API...");

            // ✅ CREAR HTTPREQUEST MANUALMENTE CON EL TOKEN
            var jsonPayload = JsonSerializer.Serialize(usuario, new JsonSerializerOptions
            {
                PropertyNamingPolicy = null // PascalCase
            });

            var request = new HttpRequestMessage(HttpMethod.Post, "/api/usuarios")
            {
                Content = new StringContent(jsonPayload, System.Text.Encoding.UTF8, "application/json")
            };

            // ✅ AGREGAR TOKEN AL HEADER
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(request);

            _logger.LogInformation($"📡 [USUARIOS] Respuesta del Core API: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"✅ [USUARIOS] Usuario creado exitosamente");

                // Deserializar la respuesta
                var result = JsonSerializer.Deserialize<object>(responseContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                return Ok(result);
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("🚫 [USUARIOS] Core API rechazó el token JWT");
                return Unauthorized("Token JWT inválido o expirado");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"❌ [USUARIOS] Error del Core API: {response.StatusCode} - {errorContent}");
                return StatusCode((int)response.StatusCode, new
                {
                    message = "Error del servicio Core",
                    details = errorContent
                });
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [USUARIOS] Error de conexión con el Core API");
            return StatusCode(503, new
            {
                message = "Servicio Core no disponible",
                details = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [USUARIOS] Error inesperado creando usuario");
            return StatusCode(500, new
            {
                message = "Error interno del servidor",
                details = ex.Message
            });
        }
    }

    // ✅ MÉTODO PARA OBTENER EL TOKEN DEL REQUEST
    private string GetTokenFromRequest()
    {
        try
        {
            var authHeader = Request.Headers["Authorization"].FirstOrDefault();
            if (authHeader != null && authHeader.StartsWith("Bearer "))
            {
                var token = authHeader.Substring("Bearer ".Length).Trim();
                _logger.LogDebug("🔐 [USUARIOS] Token extraído del header Authorization");
                return token;
            }

            _logger.LogWarning("🚫 [USUARIOS] No se encontró header Authorization con Bearer token");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ [USUARIOS] Error extrayendo token del request");
            return null;
        }
    }
}