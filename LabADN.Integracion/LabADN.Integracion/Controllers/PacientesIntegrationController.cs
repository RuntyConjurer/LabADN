using Microsoft.AspNetCore.Mvc;
using LabADN.Integracion.Services;
using LabADN.Integracion.Models;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;

namespace LabADN.Integracion.Controllers;

[ApiController]
[Route("api/integration/[controller]")]
public class PacientesIntegrationController : ControllerBase
{
    private readonly CoreApiService _coreApi;
    private readonly ILogger<PacientesIntegrationController> _logger;
    private readonly HttpClient _httpClient;

    public PacientesIntegrationController(CoreApiService coreApi, ILogger<PacientesIntegrationController> logger, IHttpClientFactory httpClientFactory)
    {
        _coreApi = coreApi;
        _logger = logger;
        _httpClient = httpClientFactory.CreateClient("CoreApi");
    }

    [HttpGet]
    [Authorize]
    public async Task<ActionResult> List([FromQuery] string? filtro = null)
    {
        _logger.LogInformation("👤 [PACIENTES] Listando pacientes - Filtro: {Filtro}", filtro ?? "Todos");

        try
        {
            // ✅ OBTENER TOKEN del request actual
            var token = GetTokenFromRequest();
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("🚫 [PACIENTES] No se encontró token JWT en el request");
                return Unauthorized("Token de autenticación no encontrado");
            }

            var endpoint = "/api/pacientes" + (filtro != null ? $"?filtro={filtro}" : "");

            _logger.LogInformation("🔐 [PACIENTES] Token JWT encontrado, llamando al Core API: {Endpoint}", endpoint);

            // ✅ CREAR HTTPREQUEST MANUALMENTE CON EL TOKEN
            var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(request);

            _logger.LogInformation($"📡 [PACIENTES] Respuesta del Core API: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"✅ [PACIENTES] Pacientes obtenidos exitosamente");

                // Deserializar la respuesta
                var result = JsonSerializer.Deserialize<List<IntegrationPaciente>>(responseContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                return Ok(result);
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("🚫 [PACIENTES] Core API rechazó el token JWT");
                return Unauthorized("Token JWT inválido o expirado");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"❌ [PACIENTES] Error del Core API: {response.StatusCode} - {errorContent}");
                return StatusCode((int)response.StatusCode, new
                {
                    message = "Error del servicio Core",
                    details = errorContent
                });
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [PACIENTES] Error de conexión con el Core API");
            _logger.LogWarning("Returning empty list - Core unavailable for pacientes list");
            return Ok(new List<IntegrationPaciente>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [PACIENTES] Error inesperado obteniendo pacientes");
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
        _logger.LogInformation("👤 [PACIENTES] Obteniendo paciente: {PacienteId}", id);

        try
        {
            // ✅ OBTENER TOKEN del request actual
            var token = GetTokenFromRequest();
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("🚫 [PACIENTES] No se encontró token JWT en el request");
                return Unauthorized("Token de autenticación no encontrado");
            }

            _logger.LogInformation("🔐 [PACIENTES] Token JWT encontrado, llamando al Core API...");

            // ✅ CREAR HTTPREQUEST MANUALMENTE CON EL TOKEN
            var request = new HttpRequestMessage(HttpMethod.Get, $"/api/pacientes/{id}");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(request);

            _logger.LogInformation($"📡 [PACIENTES] Respuesta del Core API: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"✅ [PACIENTES] Paciente {id} obtenido exitosamente");

                // Deserializar la respuesta
                var result = JsonSerializer.Deserialize<IntegrationPaciente>(responseContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                return Ok(result);
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("❌ [PACIENTES] Paciente {PacienteId} no encontrado", id);
                return NotFound("Paciente no encontrado");
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("🚫 [PACIENTES] Core API rechazó el token JWT");
                return Unauthorized("Token JWT inválido o expirado");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"❌ [PACIENTES] Error del Core API: {response.StatusCode} - {errorContent}");
                return StatusCode((int)response.StatusCode, new
                {
                    message = "Error del servicio Core",
                    details = errorContent
                });
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [PACIENTES] Error de conexión con el Core API");
            return NotFound("Paciente no encontrado o sistema no disponible");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [PACIENTES] Error inesperado obteniendo paciente");
            return StatusCode(500, new
            {
                message = "Error interno del servidor",
                details = ex.Message
            });
        }
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult> Create([FromBody] IntegrationPaciente paciente)
    {
        _logger.LogInformation("👤 [PACIENTES] Creando paciente: {Nombres} {Apellidos}", paciente.Nombres, paciente.Apellidos);

        try
        {
            // ✅ OBTENER TOKEN del request actual
            var token = GetTokenFromRequest();
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("🚫 [PACIENTES] No se encontró token JWT en el request");
                return Unauthorized("Token de autenticación no encontrado");
            }

            _logger.LogInformation("🔐 [PACIENTES] Token JWT encontrado, llamando al Core API...");

            // ✅ CREAR HTTPREQUEST MANUALMENTE CON EL TOKEN
            var jsonPayload = JsonSerializer.Serialize(paciente, new JsonSerializerOptions
            {
                PropertyNamingPolicy = null // PascalCase
            });

            var request = new HttpRequestMessage(HttpMethod.Post, "/api/pacientes")
            {
                Content = new StringContent(jsonPayload, System.Text.Encoding.UTF8, "application/json")
            };

            // ✅ AGREGAR TOKEN AL HEADER
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(request);

            _logger.LogInformation($"📡 [PACIENTES] Respuesta del Core API: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"📄 [PACIENTES] Contenido de respuesta: {responseContent}");

                // Intentar parsear el ID del paciente creado
                if (int.TryParse(responseContent, out int pacienteId) && pacienteId > 0)
                {
                    _logger.LogInformation($"✅ [PACIENTES] Paciente creado exitosamente con ID: {pacienteId}");
                    return CreatedAtAction(nameof(Get), new { id = pacienteId }, new { id = pacienteId });
                }
                else
                {
                    _logger.LogWarning($"⚠️ [PACIENTES] No se pudo obtener ID del paciente creado. Respuesta: {responseContent}");
                    return Accepted(new
                    {
                        message = "Paciente creado pero no se pudo obtener ID",
                        details = responseContent
                    });
                }
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("🚫 [PACIENTES] Core API rechazó el token JWT");
                return Unauthorized("Token JWT inválido o expirado");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"❌ [PACIENTES] Error del Core API: {response.StatusCode} - {errorContent}");
                return StatusCode((int)response.StatusCode, new
                {
                    message = "Error del servicio Core",
                    details = errorContent
                });
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [PACIENTES] Error de conexión con el Core API");
            return StatusCode(503, new
            {
                message = "Servicio Core no disponible",
                details = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [PACIENTES] Error inesperado creando paciente");
            return StatusCode(500, new
            {
                message = "Error interno del servidor",
                details = ex.Message
            });
        }
    }

    [HttpPut("{id:int}")]
    [Authorize]
    public async Task<ActionResult> Update(int id, [FromBody] IntegrationPaciente paciente)
    {
        _logger.LogInformation("👤 [PACIENTES] Actualizando paciente: {PacienteId}", id);

        try
        {
            // ✅ OBTENER TOKEN del request actual
            var token = GetTokenFromRequest();
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("🚫 [PACIENTES] No se encontró token JWT en el request");
                return Unauthorized("Token de autenticación no encontrado");
            }

            _logger.LogInformation("🔐 [PACIENTES] Token JWT encontrado, llamando al Core API...");

            // ✅ CREAR HTTPREQUEST MANUALMENTE CON EL TOKEN
            var jsonPayload = JsonSerializer.Serialize(paciente, new JsonSerializerOptions
            {
                PropertyNamingPolicy = null // PascalCase
            });

            var request = new HttpRequestMessage(HttpMethod.Put, $"/api/pacientes/{id}")
            {
                Content = new StringContent(jsonPayload, System.Text.Encoding.UTF8, "application/json")
            };

            // ✅ AGREGAR TOKEN AL HEADER
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(request);

            _logger.LogInformation($"📡 [PACIENTES] Respuesta del Core API: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation($"✅ [PACIENTES] Paciente {id} actualizado exitosamente");
                return NoContent();
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("🚫 [PACIENTES] Core API rechazó el token JWT");
                return Unauthorized("Token JWT inválido o expirado");
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("❌ [PACIENTES] Paciente {PacienteId} no encontrado", id);
                return NotFound("Paciente no encontrado");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"❌ [PACIENTES] Error del Core API: {response.StatusCode} - {errorContent}");
                return StatusCode((int)response.StatusCode, new
                {
                    message = "Error del servicio Core",
                    details = errorContent
                });
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [PACIENTES] Error de conexión con el Core API");
            return StatusCode(503, new
            {
                message = "Servicio Core no disponible",
                details = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [PACIENTES] Error inesperado actualizando paciente");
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
        _logger.LogInformation("👤 [PACIENTES] Eliminando paciente: {PacienteId}", id);

        try
        {
            // ✅ OBTENER TOKEN del request actual
            var token = GetTokenFromRequest();
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("🚫 [PACIENTES] No se encontró token JWT en el request");
                return Unauthorized("Token de autenticación no encontrado");
            }

            _logger.LogInformation("🔐 [PACIENTES] Token JWT encontrado, llamando al Core API...");

            // ✅ CREAR HTTPREQUEST MANUALMENTE CON EL TOKEN
            var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/pacientes/{id}");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(request);

            _logger.LogInformation($"📡 [PACIENTES] Respuesta del Core API: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation($"✅ [PACIENTES] Paciente {id} eliminado exitosamente");
                return NoContent();
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("🚫 [PACIENTES] Core API rechazó el token JWT");
                return Unauthorized("Token JWT inválido o expirado");
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("❌ [PACIENTES] Paciente {PacienteId} no encontrado", id);
                return NotFound("Paciente no encontrado");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"❌ [PACIENTES] Error del Core API: {response.StatusCode} - {errorContent}");
                return StatusCode((int)response.StatusCode, new
                {
                    message = "Error del servicio Core",
                    details = errorContent
                });
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [PACIENTES] Error de conexión con el Core API");
            return StatusCode(503, new
            {
                message = "Servicio Core no disponible",
                details = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [PACIENTES] Error inesperado eliminando paciente");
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
                _logger.LogDebug("🔐 [PACIENTES] Token extraído del header Authorization");
                return token;
            }

            _logger.LogWarning("🚫 [PACIENTES] No se encontró header Authorization con Bearer token");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ [PACIENTES] Error extrayendo token del request");
            return null;
        }
    }
}