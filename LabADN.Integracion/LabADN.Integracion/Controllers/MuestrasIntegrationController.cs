using Microsoft.AspNetCore.Mvc;
using LabADN.Integracion.Services;
using LabADN.Integracion.Models;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;

namespace LabADN.Integracion.Controllers;

[ApiController]
[Route("api/integration/[controller]")]
public class MuestrasIntegrationController : ControllerBase
{
    private readonly CoreApiService _coreApi;
    private readonly ILogger<MuestrasIntegrationController> _logger;
    private readonly HttpClient _httpClient;

    public MuestrasIntegrationController(CoreApiService coreApi, ILogger<MuestrasIntegrationController> logger, IHttpClientFactory httpClientFactory)
    {
        _coreApi = coreApi;
        _logger = logger;
        _httpClient = httpClientFactory.CreateClient("CoreApi");
    }

    [HttpGet("por-orden/{ordenId:int}")]
    [Authorize]
    public async Task<ActionResult> PorOrden(int ordenId)
    {
        _logger.LogInformation("🧪 [MUESTRAS] Obteniendo muestras para orden: {OrdenId}", ordenId);

        try
        {
            // ✅ OBTENER TOKEN del request actual
            var token = GetTokenFromRequest();
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("🚫 [MUESTRAS] No se encontró token JWT en el request");
                return Unauthorized("Token de autenticación no encontrado");
            }

            // ✅ CREAR HTTPREQUEST MANUALMENTE CON EL TOKEN
            var httpRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/muestras/por-orden/{ordenId}");
            httpRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(httpRequest);

            _logger.LogInformation($"📡 [MUESTRAS] Respuesta del Core API: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"✅ [MUESTRAS] Muestras obtenidas exitosamente para orden {ordenId}");

                // Deserializar la respuesta
                try
                {
                    var result = JsonSerializer.Deserialize<List<IntegrationMuestraDto>>(responseContent, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        PropertyNamingPolicy = null
                    });

                    return Ok(result);
                }
                catch (JsonException jsonEx)
                {
                    _logger.LogWarning(jsonEx, "⚠️ [MUESTRAS] Error deserializando como lista, intentando como objeto único");

                    // Intentar como objeto único
                    var singleResult = JsonSerializer.Deserialize<IntegrationMuestraDto>(responseContent, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        PropertyNamingPolicy = null
                    });

                    return Ok(new List<IntegrationMuestraDto> { singleResult });
                }
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("❌ [MUESTRAS] No se encontraron muestras para orden {OrdenId}", ordenId);
                return Ok(new List<IntegrationMuestraDto>());
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("🚫 [MUESTRAS] Core API rechazó el token JWT");
                return Unauthorized("Token JWT inválido o expirado");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"❌ [MUESTRAS] Error del Core API: {response.StatusCode} - {errorContent}");
                return StatusCode((int)response.StatusCode, new
                {
                    message = "Error del servicio Core",
                    details = errorContent
                });
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [MUESTRAS] Error de conexión con el Core API");
            _logger.LogWarning("📋 [MUESTRAS] Returning empty list - Core unavailable for muestras por orden {OrdenId}", ordenId);
            return Ok(new List<IntegrationMuestraDto>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [MUESTRAS] Error inesperado obteniendo muestras");
            return StatusCode(500, new
            {
                message = "Error interno del servidor",
                details = ex.Message
            });
        }
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult> Crear([FromBody] IntegrationMuestraDto muestra)
    {
        _logger.LogInformation("🧪 [MUESTRAS] Creando muestra para orden: {OrdenId}, tipo: {TipoMuestra}",
            muestra.OrdenId, muestra.TipoMuestra);

        try
        {
            // ✅ OBTENER TOKEN del request actual
            var token = GetTokenFromRequest();
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("🚫 [MUESTRAS] No se encontró token JWT en el request");
                return Unauthorized("Token de autenticación no encontrado");
            }

            _logger.LogInformation("🔐 [MUESTRAS] Token JWT encontrado, llamando al Core API...");

            // ✅ CREAR HTTPREQUEST MANUALMENTE CON EL TOKEN
            var jsonPayload = JsonSerializer.Serialize(muestra, new JsonSerializerOptions
            {
                PropertyNamingPolicy = null // PascalCase
            });

            var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/muestras")
            {
                Content = new StringContent(jsonPayload, System.Text.Encoding.UTF8, "application/json")
            };

            // ✅ AGREGAR TOKEN AL HEADER
            httpRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(httpRequest);

            _logger.LogInformation($"📡 [MUESTRAS] Respuesta del Core API: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"📄 [MUESTRAS] Contenido de respuesta: {responseContent}");

                // Intentar parsear el ID de la muestra creada
                if (int.TryParse(responseContent, out int muestraId) && muestraId > 0)
                {
                    _logger.LogInformation($"✅ [MUESTRAS] Muestra creada exitosamente con ID: {muestraId}");
                    return CreatedAtAction(nameof(PorOrden), new { ordenId = muestra.OrdenId }, new { id = muestraId });
                }
                else
                {
                    _logger.LogWarning($"⚠️ [MUESTRAS] No se pudo obtener ID de la muestra creada. Respuesta: {responseContent}");
                    return Accepted(new
                    {
                        message = "Muestra creada pero no se pudo obtener ID",
                        details = responseContent
                    });
                }
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("🚫 [MUESTRAS] Core API rechazó el token JWT");
                return Unauthorized("Token JWT inválido o expirado");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"❌ [MUESTRAS] Error del Core API: {response.StatusCode} - {errorContent}");
                return StatusCode((int)response.StatusCode, new
                {
                    message = "Error del servicio Core",
                    details = errorContent
                });
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [MUESTRAS] Error de conexión con el Core API");
            return StatusCode(503, new
            {
                message = "Servicio Core no disponible",
                details = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [MUESTRAS] Error inesperado creando muestra");
            return StatusCode(500, new
            {
                message = "Error interno del servidor",
                details = ex.Message
            });
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize]
    public async Task<ActionResult> Borrar(int id)
    {
        _logger.LogInformation("🗑️ [MUESTRAS] Eliminando muestra: {MuestraId}", id);

        try
        {
            // ✅ OBTENER TOKEN del request actual
            var token = GetTokenFromRequest();
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("🚫 [MUESTRAS] No se encontró token JWT en el request");
                return Unauthorized("Token de autenticación no encontrado");
            }

            // ✅ CREAR HTTPREQUEST MANUALMENTE CON EL TOKEN
            var httpRequest = new HttpRequestMessage(HttpMethod.Delete, $"/api/muestras/{id}");
            httpRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(httpRequest);

            _logger.LogInformation($"📡 [MUESTRAS] Respuesta del Core API: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation($"✅ [MUESTRAS] Muestra {id} eliminada exitosamente");
                return NoContent();
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("🚫 [MUESTRAS] Core API rechazó el token JWT");
                return Unauthorized("Token JWT inválido o expirado");
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("❌ [MUESTRAS] Muestra {MuestraId} no encontrada", id);
                return NotFound("Muestra no encontrada");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"❌ [MUESTRAS] Error del Core API: {response.StatusCode} - {errorContent}");
                return StatusCode((int)response.StatusCode, new
                {
                    message = "Error del servicio Core",
                    details = errorContent
                });
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [MUESTRAS] Error de conexión con el Core API");
            return StatusCode(503, new
            {
                message = "Servicio Core no disponible",
                details = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [MUESTRAS] Error inesperado eliminando muestra");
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
                _logger.LogDebug("🔐 [MUESTRAS] Token extraído del header Authorization");
                return token;
            }

            _logger.LogWarning("🚫 [MUESTRAS] No se encontró header Authorization con Bearer token");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ [MUESTRAS] Error extrayendo token del request");
            return null;
        }
    }
}