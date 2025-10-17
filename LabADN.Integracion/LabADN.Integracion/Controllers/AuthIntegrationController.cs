using Microsoft.AspNetCore.Mvc;
using LabADN.Integracion.Services;
using LabADN.Integracion.Models;
using LabADN.Integracion.Infrastructure;
using Dapper;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;

namespace LabADN.Integracion.Controllers;

[ApiController]
[Route("api/integration/[controller]")]
public class AuthIntegrationController : ControllerBase
{
    private readonly CoreApiService _coreApi;
    private readonly IntegracionDb _integracionDb;
    private readonly ILogger<AuthIntegrationController> _logger;
    private readonly HttpClient _httpClient;

    public AuthIntegrationController(CoreApiService coreApi, IntegracionDb integracionDb,
                                   ILogger<AuthIntegrationController> logger, IHttpClientFactory httpClientFactory)
    {
        _coreApi = coreApi;
        _integracionDb = integracionDb;
        _logger = logger;
        _httpClient = httpClientFactory.CreateClient("CoreApi");
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult> Login([FromBody] IntegrationLoginRequest req)
    {
        _logger.LogInformation("🔐 [AUTH] Intentando login para usuario: {Usuario}", req.Usuario);

        try
        {
            // ✅ USAR HTTPCLIENT MANUALMENTE (como en los otros controllers)
            var jsonPayload = JsonSerializer.Serialize(req, new JsonSerializerOptions
            {
                PropertyNamingPolicy = null // PascalCase
            });

            var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
            {
                Content = new StringContent(jsonPayload, System.Text.Encoding.UTF8, "application/json")
            };

            var response = await _httpClient.SendAsync(httpRequest);

            _logger.LogInformation($"📡 [AUTH] Respuesta del Core API: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"✅ [AUTH] Login exitoso para usuario: {req.Usuario}");
                _logger.LogInformation($"📄 [AUTH] Contenido de respuesta: {responseContent}");

                // Deserializar la respuesta
                var result = JsonSerializer.Deserialize<IntegrationUserSession>(responseContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (result != null && !string.IsNullOrEmpty(result.Token))
                {
                    // Guardar en cache local
                    await SaveTokenToCache(req.Usuario, result.Token);
                    return Ok(result);
                }
                else
                {
                    _logger.LogWarning("⚠️ [AUTH] Core respondió pero Token es NULL o vacío");
                    return Unauthorized("Error de autenticación: Token no generado");
                }
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogWarning($"❌ [AUTH] Core API rechazó login: {response.StatusCode} - {errorContent}");

                // Intentar con cache local
                return await TryLocalCache(req.Usuario);
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [AUTH] Error de conexión con el Core API");
            // Intentar con cache local
            return await TryLocalCache(req.Usuario);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [AUTH] Error inesperado en login");
            return StatusCode(500, new
            {
                message = "Error interno del servidor",
                details = ex.Message
            });
        }
    }

    [HttpPost("seed-admin")]
    [AllowAnonymous]
    public async Task<ActionResult> SeedAdmin(string usuario = "admin", string password = "Admin*123", string nombre = "Administrador")
    {
        _logger.LogInformation("🌱 [AUTH] Seed admin solicitado para: {Usuario}", usuario);

        try
        {
            // ✅ USAR HTTPCLIENT MANUALMENTE
            var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/auth/seed-admin?usuario={usuario}&password={password}&nombre={nombre}");

            var response = await _httpClient.SendAsync(httpRequest);

            _logger.LogInformation($"📡 [AUTH] Respuesta del Core API para seed: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"✅ [AUTH] Seed admin exitoso");
                return Ok(new { message = "Usuario admin creado exitosamente" });
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"❌ [AUTH] Error en seed admin: {response.StatusCode} - {errorContent}");
                return StatusCode((int)response.StatusCode, new
                {
                    message = "Error creando usuario admin",
                    details = errorContent
                });
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [AUTH] Error de conexión con el Core API para seed");
            return StatusCode(503, new
            {
                message = "Servicio Core no disponible",
                details = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [AUTH] Error inesperado en seed admin");
            return StatusCode(500, new
            {
                message = "Error interno del servidor",
                details = ex.Message
            });
        }
    }

    // ✅ MÉTODOS AUXILIARES
    private async Task SaveTokenToCache(string usuario, string token)
    {
        try
        {
            using var con = _integracionDb.Open();
            var existing = await con.QueryFirstOrDefaultAsync<LocalAuthData>(
                "SELECT * FROM integ.LocalAuthData WHERE Usuario = @Usuario",
                new { usuario });

            if (existing != null)
            {
                await con.ExecuteAsync(
                    "UPDATE integ.LocalAuthData SET Token = @Token, ExpiresAt = @ExpiresAt WHERE Usuario = @Usuario",
                    new { Token = token, ExpiresAt = DateTime.UtcNow.AddHours(24), usuario });
                _logger.LogDebug("🔄 [AUTH] Token actualizado en cache para: {Usuario}", usuario);
            }
            else
            {
                await con.ExecuteAsync(
                    "INSERT INTO integ.LocalAuthData (Usuario, Token, ExpiresAt) VALUES (@Usuario, @Token, @ExpiresAt)",
                    new { usuario, Token = token, ExpiresAt = DateTime.UtcNow.AddHours(24) });
                _logger.LogDebug("💾 [AUTH] Token guardado en cache para: {Usuario}", usuario);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ [AUTH] Error guardando token en cache para: {Usuario}", usuario);
        }
    }

    private async Task<ActionResult> TryLocalCache(string usuario)
    {
        _logger.LogWarning("⚠️ [AUTH] Core no disponible, buscando en cache para: {Usuario}", usuario);

        try
        {
            using var con = _integracionDb.Open();
            var localData = await con.QueryFirstOrDefaultAsync<LocalAuthData>(
                "SELECT * FROM integ.LocalAuthData WHERE Usuario = @Usuario AND ExpiresAt > GETUTCDATE()",
                new { usuario });

            if (localData != null)
            {
                _logger.LogInformation("🔄 [AUTH] Usando datos cacheados para: {Usuario}", usuario);

                var cachedSession = new IntegrationUserSession(
                    UsuarioId: 0,
                    Usuario: usuario,
                    Nombre: "Usuario (Cache)",
                    Rol: "User",
                    Token: localData.Token
                );

                return Ok(cachedSession);
            }

            _logger.LogWarning("❌ [AUTH] No hay datos en cache para: {Usuario}", usuario);
            return Unauthorized("Credenciales inválidas o sistema no disponible");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ [AUTH] Error accediendo a cache local para: {Usuario}", usuario);
            return Unauthorized("Sistema de autenticación no disponible");
        }
    }

    // ✅ MÉTODO PARA OBTENER EL TOKEN DEL REQUEST (si lo necesitas para otros métodos)
    private string GetTokenFromRequest()
    {
        try
        {
            var authHeader = Request.Headers["Authorization"].FirstOrDefault();
            if (authHeader != null && authHeader.StartsWith("Bearer "))
            {
                var token = authHeader.Substring("Bearer ".Length).Trim();
                _logger.LogDebug("🔐 [AUTH] Token extraído del header Authorization");
                return token;
            }

            _logger.LogWarning("🚫 [AUTH] No se encontró header Authorization con Bearer token");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ [AUTH] Error extrayendo token del request");
            return null;
        }
    }
}