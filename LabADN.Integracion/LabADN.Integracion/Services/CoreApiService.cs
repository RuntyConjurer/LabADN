using System.Text.Json;
using LabADN.Integracion.Infrastructure;
using LabADN.Integracion.Models;
using Dapper;

namespace LabADN.Integracion.Services;

public class CoreApiService
{
    private readonly HttpClient _httpClient;
    private readonly IntegracionDb _integracionDb;
    private readonly ILogger<CoreApiService> _logger;

    public CoreApiService(HttpClient httpClient, IntegracionDb integracionDb, ILogger<CoreApiService> logger)
    {
        _httpClient = httpClient;
        _integracionDb = integracionDb;
        _logger = logger;

        // ✅ VERIFICAR que el HttpClient tiene BaseAddress
        if (_httpClient.BaseAddress == null)
        {
            _logger.LogError("💥 [CORE API] HttpClient BaseAddress es NULL!");
        }
        else
        {
            _logger.LogInformation("🔗 [CORE API] HttpClient configurado con BaseAddress: {BaseAddress}", _httpClient.BaseAddress);
        }
    }

    public async Task<T?> CallCoreApi<T>(string endpoint, object? payload = null, string method = "POST")
    {
        try
        {
            // ✅ VERIFICAR BaseAddress
            if (_httpClient.BaseAddress == null)
            {
                _logger.LogError("💥 [CORE API] HttpClient BaseAddress es NULL - no se puede hacer la llamada");
                return default(T);
            }

            _logger.LogInformation("🔗 [CORE API] Iniciando llamada: {Method} {Endpoint}", method, endpoint);
            _logger.LogInformation("🔗 [CORE API] BaseAddress: {BaseAddress}", _httpClient.BaseAddress);

            // ✅ Asegurarse de que el endpoint no empiece con /
            if (endpoint.StartsWith("/"))
                endpoint = endpoint.Substring(1);

            var fullUrl = $"{_httpClient.BaseAddress}{endpoint}";
            _logger.LogInformation("🌐 [CORE API] URL completa: {FullUrl}", fullUrl);

            HttpResponseMessage response;

            if (method == "GET")
            {
                _logger.LogDebug("⬇️ [CORE API] Enviando GET request");
                response = await _httpClient.GetAsync(endpoint);
            }
            else if (method == "POST")
            {
                _logger.LogDebug("📨 [CORE API] Enviando POST request");

                // ✅ USAR PASCAL CASE para coincidir con el Core
                var jsonPayload = JsonSerializer.Serialize(payload, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = null // Esto usa PascalCase
                });
                _logger.LogInformation("📦 [CORE API] JSON enviado (PascalCase): {JsonPayload}", jsonPayload);

                var content = new StringContent(jsonPayload, System.Text.Encoding.UTF8, "application/json");
                response = await _httpClient.PostAsync(endpoint, content);
            }
            else if (method == "PUT")
            {
                _logger.LogDebug("🔄 [CORE API] Enviando PUT request");

                // ✅ USAR PASCAL CASE para coincidir con el Core
                var jsonPayload = JsonSerializer.Serialize(payload, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = null // Esto usa PascalCase
                });
                _logger.LogInformation("📦 [CORE API] JSON enviado (PascalCase): {JsonPayload}", jsonPayload);

                var content = new StringContent(jsonPayload, System.Text.Encoding.UTF8, "application/json");
                response = await _httpClient.PutAsync(endpoint, content);
            }
            else if (method == "DELETE")
            {
                _logger.LogDebug("🗑️ [CORE API] Enviando DELETE request");
                response = await _httpClient.DeleteAsync(endpoint);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("✅ [CORE API] DELETE exitoso para {Endpoint}", endpoint);
                    return (T)(object)true;
                }

                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("❌ [CORE API] DELETE falló: {StatusCode} para {Endpoint} - {Error}",
                    response.StatusCode, endpoint, errorContent);
                return default(T);
            }
            else
            {
                _logger.LogError("🚫 [CORE API] Método HTTP no soportado: {Method}", method);
                throw new ArgumentException($"Método HTTP no soportado: {method}");
            }

            _logger.LogDebug("📡 [CORE API] Response Status: {StatusCode}", response.StatusCode);

            if (response.IsSuccessStatusCode)
            {
                if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
                {
                    _logger.LogInformation("✅ [CORE API] NoContent exitoso para {Endpoint}", endpoint);
                    return default(T);
                }

                // ✅ DEBUG CRÍTICO: Obtener la respuesta CRUDA
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("✅ [CORE API] Respuesta exitosa para {Endpoint}", endpoint);
                _logger.LogInformation("📄 [CORE API] Contenido CRUDO de respuesta: {Content}", responseContent);

                try
                {
                    // ✅ Deserializar con opciones flexibles
                    var result = await response.Content.ReadFromJsonAsync<T>(new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = null,
                        PropertyNameCaseInsensitive = true
                    });

                    // ✅ DEBUG DETALLADO para UserSession
                    if (result is IntegrationUserSession userSession)
                    {
                        _logger.LogInformation("🔐 [CORE API] UserSession deserializada - UsuarioId: {UsuarioId}, Usuario: {Usuario}, Nombre: {Nombre}, Rol: {Rol}, Token: {Token}",
                            userSession.UsuarioId,
                            userSession.Usuario,
                            userSession.Nombre,
                            userSession.Rol,
                            string.IsNullOrEmpty(userSession.Token) ? "NULL" : "VÁLIDO (" + userSession.Token.Substring(0, Math.Min(20, userSession.Token.Length)) + "...)");
                    }
                    else if (result == null)
                    {
                        _logger.LogWarning("⚠️ [CORE API] Deserialización devolvió NULL");
                    }
                    else
                    {
                        _logger.LogInformation("🔍 [CORE API] Tipo deserializado: {Type}", result.GetType().Name);
                    }

                    return result;
                }
                catch (JsonException jsonEx)
                {
                    _logger.LogError(jsonEx, "📄 [CORE API] Error deserializando JSON para {Endpoint}", endpoint);

                    // ✅ DEBUG ADICIONAL: Intentar deserializar como dynamic para ver la estructura
                    try
                    {
                        var dynamicResult = JsonSerializer.Deserialize<JsonElement>(responseContent);
                        _logger.LogInformation("🔍 [CORE API] Estructura JSON real: {JsonStructure}", dynamicResult.ToString());

                        if (dynamicResult.ValueKind == JsonValueKind.Object)
                        {
                            _logger.LogInformation("🔍 [CORE API] Propiedades encontradas:");
                            foreach (var prop in dynamicResult.EnumerateObject())
                            {
                                _logger.LogInformation("🔍 [CORE API]   - {PropertyName}: {PropertyValue} (Tipo: {ValueKind})",
                                    prop.Name, prop.Value, prop.Value.ValueKind);
                            }
                        }
                    }
                    catch (Exception debugEx)
                    {
                        _logger.LogError(debugEx, "🔍 [CORE API] Error en debug adicional");
                    }

                    return default(T);
                }
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("❌ [CORE API] Error {StatusCode} para {Endpoint}", response.StatusCode, endpoint);
                _logger.LogDebug("📄 [CORE API] Contenido de error: {ErrorContent}", errorContent);
                return default(T);
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "🌐 [CORE API] Error de conexión para {Endpoint}", endpoint);
            _logger.LogWarning("💾 [CORE API] Almacenando transacción pendiente para {Endpoint}", endpoint);

            // Store for later processing (solo para POST/PUT)
            if (payload != null && (method == "POST" || method == "PUT"))
            {
                try
                {
                    using var con = _integracionDb.Open();
                    var affectedRows = await con.ExecuteAsync(@"
                        INSERT INTO integ.PendingTransactions (Endpoint, Payload)
                        VALUES (@Endpoint, @Payload)",
                        new
                        {
                            Endpoint = $"{method}:{endpoint}",
                            Payload = JsonSerializer.Serialize(payload, new JsonSerializerOptions
                            {
                                PropertyNamingPolicy = null
                            })
                        });

                    if (affectedRows > 0)
                    {
                        _logger.LogInformation("💾 [CORE API] Transacción pendiente guardada exitosamente para {Endpoint}", endpoint);
                    }
                    else
                    {
                        _logger.LogError("💾 [CORE API] Error: No se pudo guardar transacción pendiente para {Endpoint}", endpoint);
                    }
                }
                catch (Exception dbEx)
                {
                    _logger.LogError(dbEx, "💥 [CORE API] Error crítico al guardar transacción pendiente para {Endpoint}", endpoint);
                }
            }
            else
            {
                _logger.LogDebug("💾 [CORE API] No se almacena transacción pendiente para {Method} {Endpoint}", method, endpoint);
            }

            return default(T);
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "⏰ [CORE API] Timeout para {Endpoint}", endpoint);
            return default(T);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "🔗 [CORE API] Error de configuración HttpClient para {Endpoint}", endpoint);
            return default(T);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [CORE API] Error inesperado para {Endpoint}", endpoint);
            return default(T);
        }
    }

    public async Task<IEnumerable<PendingTransaction>> GetPendingTransactions()
    {
        _logger.LogDebug("📋 [CORE API] Obteniendo transacciones pendientes");
        try
        {
            using var con = _integracionDb.Open();
            var transactions = await con.QueryAsync<PendingTransaction>(
                "SELECT * FROM integ.PendingTransactions WHERE Processed = 0 ORDER BY CreatedAt");

            _logger.LogInformation("📋 [CORE API] Se encontraron {Count} transacciones pendientes", transactions.Count());
            return transactions;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [CORE API] Error obteniendo transacciones pendientes");
            return Enumerable.Empty<PendingTransaction>();
        }
    }

    public async Task MarkAsProcessed(int pendingTransactionId)
    {
        _logger.LogDebug("✅ [CORE API] Marcando transacción {Id} como procesada", pendingTransactionId);
        try
        {
            using var con = _integracionDb.Open();
            var affectedRows = await con.ExecuteAsync(
                "UPDATE integ.PendingTransactions SET Processed = 1, ProcessedAt = GETUTCDATE() WHERE PendingTransactionId = @Id",
                new { Id = pendingTransactionId });

            if (affectedRows > 0)
            {
                _logger.LogInformation("✅ [CORE API] Transacción {Id} marcada como procesada", pendingTransactionId);
            }
            else
            {
                _logger.LogWarning("⚠️ [CORE API] Transacción {Id} no encontrada para marcar como procesada", pendingTransactionId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [CORE API] Error marcando transacción {Id} como procesada", pendingTransactionId);
        }
    }

    // Método adicional para procesar transacciones pendientes
    public async Task ProcessPendingTransactions()
    {
        _logger.LogInformation("🔄 [CORE API] Procesando transacciones pendientes");

        var pendingTransactions = await GetPendingTransactions();
        foreach (var transaction in pendingTransactions)
        {
            try
            {
                _logger.LogDebug("🔄 [CORE API] Procesando transacción {Id}: {Endpoint}",
                    transaction.PendingTransactionId, transaction.Endpoint);

                // Extraer método y endpoint
                var parts = transaction.Endpoint.Split(':');
                if (parts.Length == 2)
                {
                    var transactionMethod = parts[0];
                    var transactionEndpoint = parts[1];

                    // ✅ Usar PascalCase también para deserializar el payload almacenado
                    var payload = JsonSerializer.Deserialize<object>(transaction.Payload, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = null
                    });

                    // Reintentar la llamada
                    var result = await CallCoreApi<object>(transactionEndpoint, payload, transactionMethod);

                    if (result != null)
                    {
                        await MarkAsProcessed(transaction.PendingTransactionId);
                        _logger.LogInformation("✅ [CORE API] Transacción {Id} procesada exitosamente",
                            transaction.PendingTransactionId);
                    }
                    else
                    {
                        _logger.LogWarning("⚠️ [CORE API] Transacción {Id} aún no se puede procesar",
                            transaction.PendingTransactionId);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "💥 [CORE API] Error procesando transacción {Id}",
                    transaction.PendingTransactionId);
            }
        }
    }
}