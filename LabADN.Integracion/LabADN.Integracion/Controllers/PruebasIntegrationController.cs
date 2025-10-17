using Microsoft.AspNetCore.Mvc;
using LabADN.Integracion.Services;
using LabADN.Integracion.Models;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;

namespace LabADN.Integracion.Controllers;

[ApiController]
[Route("api/integration/[controller]")]
public class PruebasIntegrationController : ControllerBase
{
    private readonly CoreApiService _coreApi;
    private readonly ILogger<PruebasIntegrationController> _logger;
    private readonly HttpClient _httpClient;

    public PruebasIntegrationController(CoreApiService coreApi, ILogger<PruebasIntegrationController> logger, IHttpClientFactory httpClientFactory)
    {
        _coreApi = coreApi;
        _logger = logger;
        _httpClient = httpClientFactory.CreateClient("CoreApi");
    }

    [HttpGet]
    [Authorize]
    public async Task<ActionResult> List()
    {
        _logger.LogInformation("🧪 [PRUEBAS] Listando todas las pruebas");

        try
        {
            // ✅ OBTENER TOKEN del request actual
            var token = GetTokenFromRequest();
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("🚫 [PRUEBAS] No se encontró token JWT en el request");
                return Unauthorized("Token de autenticación no encontrado");
            }

            // ✅ CREAR HTTPREQUEST MANUALMENTE CON EL TOKEN
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/pruebas");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(request);

            _logger.LogInformation($"📡 [PRUEBAS] Respuesta del Core API: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"✅ [PRUEBAS] Pruebas obtenidas exitosamente");

                // Deserializar la respuesta
                var result = JsonSerializer.Deserialize<List<IntegrationPruebaDto>>(responseContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                return Ok(result);
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("🚫 [PRUEBAS] Core API rechazó el token JWT");
                return Unauthorized("Token JWT inválido o expirado");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"❌ [PRUEBAS] Error del Core API: {response.StatusCode} - {errorContent}");
                return StatusCode((int)response.StatusCode, new
                {
                    message = "Error del servicio Core",
                    details = errorContent
                });
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [PRUEBAS] Error de conexión con el Core API");
            _logger.LogWarning("Returning empty list - Core unavailable for pruebas list");
            return Ok(new List<IntegrationPruebaDto>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [PRUEBAS] Error inesperado obteniendo pruebas");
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
        _logger.LogInformation("🧪 [PRUEBAS] Obteniendo prueba: {PruebaId}", id);

        try
        {
            // ✅ OBTENER TOKEN del request actual
            var token = GetTokenFromRequest();
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("🚫 [PRUEBAS] No se encontró token JWT en el request");
                return Unauthorized("Token de autenticación no encontrado");
            }

            // ✅ CREAR HTTPREQUEST MANUALMENTE CON EL TOKEN
            var request = new HttpRequestMessage(HttpMethod.Get, $"/api/pruebas/{id}");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(request);

            _logger.LogInformation($"📡 [PRUEBAS] Respuesta del Core API: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"✅ [PRUEBAS] Prueba {id} obtenida exitosamente");

                // Deserializar la respuesta
                var result = JsonSerializer.Deserialize<IntegrationPruebaDto>(responseContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                return Ok(result);
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("❌ [PRUEBAS] Prueba {PruebaId} no encontrada", id);
                return NotFound("Prueba no encontrada");
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("🚫 [PRUEBAS] Core API rechazó el token JWT");
                return Unauthorized("Token JWT inválido o expirado");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"❌ [PRUEBAS] Error del Core API: {response.StatusCode} - {errorContent}");
                return StatusCode((int)response.StatusCode, new
                {
                    message = "Error del servicio Core",
                    details = errorContent
                });
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [PRUEBAS] Error de conexión con el Core API");
            return NotFound("Prueba no encontrada o sistema no disponible");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [PRUEBAS] Error inesperado obteniendo prueba");
            return StatusCode(500, new
            {
                message = "Error interno del servidor",
                details = ex.Message
            });
        }
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult> Create([FromBody] IntegrationPruebaDto prueba)
    {
        _logger.LogInformation("🧪 [PRUEBAS] Creando prueba: {Nombre}", prueba.Nombre);

        try
        {
            // ✅ OBTENER TOKEN del request actual
            var token = GetTokenFromRequest();
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("🚫 [PRUEBAS] No se encontró token JWT en el request");
                return Unauthorized("Token de autenticación no encontrado");
            }

            _logger.LogInformation("🔐 [PRUEBAS] Token JWT encontrado, llamando al Core API...");

            // ✅ CREAR HTTPREQUEST MANUALMENTE CON EL TOKEN
            var jsonPayload = JsonSerializer.Serialize(prueba, new JsonSerializerOptions
            {
                PropertyNamingPolicy = null // PascalCase
            });

            var request = new HttpRequestMessage(HttpMethod.Post, "/api/pruebas")
            {
                Content = new StringContent(jsonPayload, System.Text.Encoding.UTF8, "application/json")
            };

            // ✅ AGREGAR TOKEN AL HEADER
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(request);

            _logger.LogInformation($"📡 [PRUEBAS] Respuesta del Core API: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"📄 [PRUEBAS] Contenido de respuesta: {responseContent}");

                // Intentar parsear el ID de la prueba creada
                if (int.TryParse(responseContent, out int pruebaId) && pruebaId > 0)
                {
                    _logger.LogInformation($"✅ [PRUEBAS] Prueba creada exitosamente con ID: {pruebaId}");
                    return CreatedAtAction(nameof(Get), new { id = pruebaId }, new { id = pruebaId });
                }
                else
                {
                    _logger.LogWarning($"⚠️ [PRUEBAS] No se pudo obtener ID de la prueba creada. Respuesta: {responseContent}");
                    return Accepted(new
                    {
                        message = "Prueba creada pero no se pudo obtener ID",
                        details = responseContent
                    });
                }
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("🚫 [PRUEBAS] Core API rechazó el token JWT");
                return Unauthorized("Token JWT inválido o expirado");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"❌ [PRUEBAS] Error del Core API: {response.StatusCode} - {errorContent}");
                return StatusCode((int)response.StatusCode, new
                {
                    message = "Error del servicio Core",
                    details = errorContent
                });
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [PRUEBAS] Error de conexión con el Core API");
            return StatusCode(503, new
            {
                message = "Servicio Core no disponible",
                details = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [PRUEBAS] Error inesperado creando prueba");
            return StatusCode(500, new
            {
                message = "Error interno del servidor",
                details = ex.Message
            });
        }
    }

    [HttpPut("{id:int}")]
    [Authorize]
    public async Task<ActionResult> Update(int id, [FromBody] IntegrationPruebaDto prueba)
    {
        _logger.LogInformation("🧪 [PRUEBAS] Actualizando prueba: {PruebaId}", id);

        try
        {
            // ✅ OBTENER TOKEN del request actual
            var token = GetTokenFromRequest();
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("🚫 [PRUEBAS] No se encontró token JWT en el request");
                return Unauthorized("Token de autenticación no encontrado");
            }

            _logger.LogInformation("🔐 [PRUEBAS] Token JWT encontrado, llamando al Core API...");

            // ✅ CREAR HTTPREQUEST MANUALMENTE CON EL TOKEN
            var jsonPayload = JsonSerializer.Serialize(prueba, new JsonSerializerOptions
            {
                PropertyNamingPolicy = null // PascalCase
            });

            var request = new HttpRequestMessage(HttpMethod.Put, $"/api/pruebas/{id}")
            {
                Content = new StringContent(jsonPayload, System.Text.Encoding.UTF8, "application/json")
            };

            // ✅ AGREGAR TOKEN AL HEADER
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(request);

            _logger.LogInformation($"📡 [PRUEBAS] Respuesta del Core API: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation($"✅ [PRUEBAS] Prueba {id} actualizada exitosamente");
                return NoContent();
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("🚫 [PRUEBAS] Core API rechazó el token JWT");
                return Unauthorized("Token JWT inválido o expirado");
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("❌ [PRUEBAS] Prueba {PruebaId} no encontrada", id);
                return NotFound("Prueba no encontrada");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"❌ [PRUEBAS] Error del Core API: {response.StatusCode} - {errorContent}");
                return StatusCode((int)response.StatusCode, new
                {
                    message = "Error del servicio Core",
                    details = errorContent
                });
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [PRUEBAS] Error de conexión con el Core API");
            return StatusCode(503, new
            {
                message = "Servicio Core no disponible",
                details = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [PRUEBAS] Error inesperado actualizando prueba");
            return StatusCode(500, new
            {
                message = "Error interno del servidor",
                details = ex.Message
            });
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize]
    public async Task<ActionResult> Delete(int id)
    {
        _logger.LogInformation("🧪 [PRUEBAS] Eliminando prueba: {PruebaId}", id);

        try
        {
            // ✅ OBTENER TOKEN del request actual
            var token = GetTokenFromRequest();
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("🚫 [PRUEBAS] No se encontró token JWT en el request");
                return Unauthorized("Token de autenticación no encontrado");
            }

            // ✅ CREAR HTTPREQUEST MANUALMENTE CON EL TOKEN
            var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/pruebas/{id}");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(request);

            _logger.LogInformation($"📡 [PRUEBAS] Respuesta del Core API: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation($"✅ [PRUEBAS] Prueba {id} eliminada exitosamente");
                return NoContent();
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("🚫 [PRUEBAS] Core API rechazó el token JWT");
                return Unauthorized("Token JWT inválido o expirado");
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("❌ [PRUEBAS] Prueba {PruebaId} no encontrada", id);
                return NotFound("Prueba no encontrada");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"❌ [PRUEBAS] Error del Core API: {response.StatusCode} - {errorContent}");
                return StatusCode((int)response.StatusCode, new
                {
                    message = "Error del servicio Core",
                    details = errorContent
                });
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [PRUEBAS] Error de conexión con el Core API");
            return StatusCode(503, new
            {
                message = "Servicio Core no disponible",
                details = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [PRUEBAS] Error inesperado eliminando prueba");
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
                _logger.LogDebug("🔐 [PRUEBAS] Token extraído del header Authorization");
                return token;
            }

            _logger.LogWarning("🚫 [PRUEBAS] No se encontró header Authorization con Bearer token");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ [PRUEBAS] Error extrayendo token del request");
            return null;
        }
    }
}