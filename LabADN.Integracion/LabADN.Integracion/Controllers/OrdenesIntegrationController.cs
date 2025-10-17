using Microsoft.AspNetCore.Mvc;
using LabADN.Integracion.Services;
using LabADN.Integracion.Models;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;

namespace LabADN.Integracion.Controllers;

[ApiController]
[Route("api/integration/[controller]")]
public class OrdenesIntegrationController : ControllerBase
{
    private readonly CoreApiService _coreApi;
    private readonly ILogger<OrdenesIntegrationController> _logger;
    private readonly HttpClient _httpClient;

    public OrdenesIntegrationController(CoreApiService coreApi, ILogger<OrdenesIntegrationController> logger, IHttpClientFactory httpClientFactory)
    {
        _coreApi = coreApi;
        _logger = logger;
        _httpClient = httpClientFactory.CreateClient("CoreApi");
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult> Crear([FromBody] IntegrationOrdenCrearRequest request)
    {
        _logger.LogInformation("📋 [ORDENES] Creando orden para paciente: {PacienteId}", request.PacienteId);

        try
        {
            // ✅ OBTENER TOKEN del request actual
            var token = GetTokenFromRequest();
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("🚫 [ORDENES] No se encontró token JWT en el request");
                return Unauthorized("Token de autenticación no encontrado");
            }

            _logger.LogInformation("🔐 [ORDENES] Token JWT encontrado, llamando al Core API...");

            // ✅ CREAR HTTPREQUEST MANUALMENTE CON EL TOKEN
            var jsonPayload = JsonSerializer.Serialize(request, new JsonSerializerOptions
            {
                PropertyNamingPolicy = null // PascalCase
            });

            var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/ordenes")
            {
                Content = new StringContent(jsonPayload, System.Text.Encoding.UTF8, "application/json")
            };

            // ✅ AGREGAR TOKEN AL HEADER
            httpRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(httpRequest);

            _logger.LogInformation($"📡 [ORDENES] Respuesta del Core API: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"📄 [ORDENES] Contenido de respuesta: {responseContent}");

                // Intentar parsear el ID de la orden creada
                if (int.TryParse(responseContent, out int ordenId) && ordenId > 0)
                {
                    _logger.LogInformation($"✅ [ORDENES] Orden creada exitosamente con ID: {ordenId}");
                    return CreatedAtAction(nameof(Get), new { id = ordenId }, new { id = ordenId });
                }
                else
                {
                    _logger.LogWarning($"⚠️ [ORDENES] No se pudo obtener ID de la orden creada. Respuesta: {responseContent}");
                    return Accepted(new
                    {
                        message = "Orden creada pero no se pudo obtener ID",
                        details = responseContent
                    });
                }
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("🚫 [ORDENES] Core API rechazó el token JWT");
                return Unauthorized("Token JWT inválido o expirado");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"❌ [ORDENES] Error del Core API: {response.StatusCode} - {errorContent}");
                return StatusCode((int)response.StatusCode, new
                {
                    message = "Error del servicio Core",
                    details = errorContent
                });
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [ORDENES] Error de conexión con el Core API");
            return StatusCode(503, new
            {
                message = "Servicio Core no disponible",
                details = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [ORDENES] Error inesperado creando orden");
            return StatusCode(500, new
            {
                message = "Error interno del servidor",
                details = ex.Message
            });
        }
    }

    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<ActionResult> Get(int id)
    {
        _logger.LogInformation("📋 [ORDENES] Obteniendo orden: {OrdenId}", id);

        try
        {
            // ✅ OBTENER TOKEN del request actual
            var token = GetTokenFromRequest();
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("🚫 [ORDENES] No se encontró token JWT en el request");
                return Unauthorized("Token de autenticación no encontrado");
            }

            // ✅ CREAR HTTPREQUEST MANUALMENTE CON EL TOKEN
            var httpRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/ordenes/{id}");
            httpRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(httpRequest);

            _logger.LogInformation($"📡 [ORDENES] Respuesta del Core API: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"✅ [ORDENES] Orden obtenida exitosamente");

                // Deserializar la respuesta
                var result = JsonSerializer.Deserialize<object>(responseContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                return Ok(result);
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("❌ [ORDENES] Orden no encontrada");
                return NotFound("Orden no encontrada");
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("🚫 [ORDENES] Core API rechazó el token JWT");
                return Unauthorized("Token JWT inválido o expirado");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"❌ [ORDENES] Error del Core API: {response.StatusCode} - {errorContent}");
                return StatusCode((int)response.StatusCode, new
                {
                    message = "Error del servicio Core",
                    details = errorContent
                });
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [ORDENES] Error de conexión con el Core API");
            return StatusCode(503, new
            {
                message = "Servicio Core no disponible",
                details = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [ORDENES] Error inesperado obteniendo orden");
            return StatusCode(500, new
            {
                message = "Error interno del servidor",
                details = ex.Message
            });
        }
    }

    [HttpPut("{id:int}/estado")]
    [Authorize]
    public async Task<ActionResult> CambiarEstado(int id, [FromBody] IntegrationOrdenEstadoDto dto)
    {
        _logger.LogInformation("🔄 [ORDENES] Cambiando estado de orden: {OrdenId} a {Estado}", id, dto.Estado);

        try
        {
            // ✅ OBTENER TOKEN del request actual
            var token = GetTokenFromRequest();
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("🚫 [ORDENES] No se encontró token JWT en el request");
                return Unauthorized("Token de autenticación no encontrado");
            }

            // ✅ CREAR HTTPREQUEST MANUALMENTE CON EL TOKEN
            var jsonPayload = JsonSerializer.Serialize(dto, new JsonSerializerOptions
            {
                PropertyNamingPolicy = null // PascalCase
            });

            var httpRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/ordenes/{id}/estado")
            {
                Content = new StringContent(jsonPayload, System.Text.Encoding.UTF8, "application/json")
            };

            httpRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(httpRequest);

            _logger.LogInformation($"📡 [ORDENES] Respuesta del Core API: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation($"✅ [ORDENES] Estado de orden {id} cambiado exitosamente a {dto.Estado}");
                return NoContent();
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("🚫 [ORDENES] Core API rechazó el token JWT");
                return Unauthorized("Token JWT inválido o expirado");
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("❌ [ORDENES] Orden no encontrada");
                return NotFound("Orden no encontrada");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"❌ [ORDENES] Error del Core API: {response.StatusCode} - {errorContent}");
                return StatusCode((int)response.StatusCode, new
                {
                    message = "Error del servicio Core",
                    details = errorContent
                });
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [ORDENES] Error de conexión con el Core API");
            return StatusCode(503, new
            {
                message = "Servicio Core no disponible",
                details = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [ORDENES] Error inesperado cambiando estado de orden");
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
                _logger.LogDebug("🔐 [ORDENES] Token extraído del header Authorization");
                return token;
            }

            _logger.LogWarning("🚫 [ORDENES] No se encontró header Authorization con Bearer token");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ [ORDENES] Error extrayendo token del request");
            return null;
        }
    }
}