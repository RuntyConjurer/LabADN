using Microsoft.AspNetCore.Mvc;
using LabADN.Integracion.Services;
using LabADN.Integracion.Models;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;

namespace LabADN.Integracion.Controllers;

[ApiController]
[Route("api/integration/[controller]")]
public class ResultadosIntegrationController : ControllerBase
{
    private readonly CoreApiService _coreApi;
    private readonly ILogger<ResultadosIntegrationController> _logger;
    private readonly HttpClient _httpClient;

    public ResultadosIntegrationController(CoreApiService coreApi, ILogger<ResultadosIntegrationController> logger, IHttpClientFactory httpClientFactory)
    {
        _coreApi = coreApi;
        _logger = logger;
        _httpClient = httpClientFactory.CreateClient("CoreApi");
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult> Upsert([FromBody] IntegrationResultadoDto resultado)
    {
        _logger.LogInformation("📊 [RESULTADOS] Upsert resultado para OrdenDetalle: {OrdenDetalleId}",
             resultado.OrdenDetalleId); 

        try
        {
            // ✅ OBTENER TOKEN del request actual
            var token = GetTokenFromRequest();
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("🚫 [RESULTADOS] No se encontró token JWT en el request");
                return Unauthorized("Token de autenticación no encontrado");
            }

            _logger.LogInformation("🔐 [RESULTADOS] Token JWT encontrado, llamando al Core API...");

            // ✅ CREAR HTTPREQUEST MANUALMENTE CON EL TOKEN
            var jsonPayload = JsonSerializer.Serialize(resultado, new JsonSerializerOptions
            {
                PropertyNamingPolicy = null // PascalCase
            });

            var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/resultados")
            {
                Content = new StringContent(jsonPayload, System.Text.Encoding.UTF8, "application/json")
            };

            // ✅ AGREGAR TOKEN AL HEADER
            httpRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(httpRequest);

            _logger.LogInformation($"📡 [RESULTADOS] Respuesta del Core API: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"📄 [RESULTADOS] Contenido de respuesta: {responseContent}");

                // Intentar parsear el ID del resultado
                if (int.TryParse(responseContent, out int resultadoId) && resultadoId > 0)
                {
                    _logger.LogInformation($"✅ [RESULTADOS] Resultado procesado exitosamente con ID: {resultadoId}");
                    return Ok(new { id = resultadoId });
                }
                else
                {
                    _logger.LogWarning($"⚠️ [RESULTADOS] No se pudo obtener ID del resultado. Respuesta: {responseContent}");
                    return Ok(new
                    {
                        message = "Resultado procesado pero no se pudo obtener ID",
                        details = responseContent
                    });
                }
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("🚫 [RESULTADOS] Core API rechazó el token JWT");
                return Unauthorized("Token JWT inválido o expirado");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"❌ [RESULTADOS] Error del Core API: {response.StatusCode} - {errorContent}");
                return StatusCode((int)response.StatusCode, new
                {
                    message = "Error del servicio Core",
                    details = errorContent
                });
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [RESULTADOS] Error de conexión con el Core API");
            return StatusCode(503, new
            {
                message = "Servicio Core no disponible",
                details = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [RESULTADOS] Error inesperado procesando resultado");
            return StatusCode(500, new
            {
                message = "Error interno del servidor",
                details = ex.Message
            });
        }
    }

    [HttpGet("por-orden/{ordenId:int}")]
    [Authorize]
    public async Task<ActionResult> ListarPorOrden(int ordenId)
    {
        _logger.LogInformation("📋 [RESULTADOS] Listando resultados para orden: {OrdenId}", ordenId);

        try
        {
            // ✅ OBTENER TOKEN del request actual
            var token = GetTokenFromRequest();
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("🚫 [RESULTADOS] No se encontró token JWT en el request");
                return Unauthorized("Token de autenticación no encontrado");
            }

            // ✅ CREAR HTTPREQUEST MANUALMENTE CON EL TOKEN
            var httpRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/resultados/por-orden/{ordenId}");
            httpRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(httpRequest);

            _logger.LogInformation($"📡 [RESULTADOS] Respuesta del Core API: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"✅ [RESULTADOS] Resultados obtenidos exitosamente para orden {ordenId}");

                // Deserializar la respuesta
                try
                {
                    var result = JsonSerializer.Deserialize<List<object>>(responseContent, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                    return Ok(result);
                }
                catch (JsonException)
                {
                    // Si no es una lista, devolver como objeto simple
                    var result = JsonSerializer.Deserialize<object>(responseContent, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                    return Ok(result);
                }
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("❌ [RESULTADOS] No se encontraron resultados para orden {OrdenId}", ordenId);
                return Ok(new List<object>());
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("🚫 [RESULTADOS] Core API rechazó el token JWT");
                return Unauthorized("Token JWT inválido o expirado");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"❌ [RESULTADOS] Error del Core API: {response.StatusCode} - {errorContent}");
                return StatusCode((int)response.StatusCode, new
                {
                    message = "Error del servicio Core",
                    details = errorContent
                });
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [RESULTADOS] Error de conexión con el Core API");
            _logger.LogWarning("📋 [RESULTADOS] Returning empty list - Core unavailable for resultados por orden {OrdenId}", ordenId);
            return Ok(new List<object>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [RESULTADOS] Error inesperado obteniendo resultados");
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
                _logger.LogDebug("🔐 [RESULTADOS] Token extraído del header Authorization");
                return token;
            }

            _logger.LogWarning("🚫 [RESULTADOS] No se encontró header Authorization con Bearer token");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ [RESULTADOS] Error extrayendo token del request");
            return null;
        }
    }
}