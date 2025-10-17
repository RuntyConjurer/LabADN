using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace LabADN.Integracion.Models;

public class PendingTransaction
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int PendingTransactionId { get; set; }

    [Required]
    [StringLength(500)]
    public string Endpoint { get; set; } = string.Empty;

    [Required]
    public string Payload { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool Processed { get; set; } = false;

    public DateTime? ProcessedAt { get; set; }
}

// Modelo para datos de autenticación local
public class LocalAuthData
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int LocalAuthDataId { get; set; }

    [Required]
    [StringLength(100)]
    public string Usuario { get; set; } = string.Empty;

    [Required]
    public string Token { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// Modelos DTO que necesitas para los requests
public record IntegrationLoginRequest(string Usuario, string Password);

public record IntegrationUserSession(int UsuarioId, string Usuario, string Nombre, string Rol, string Token);


// Copia los records de tus controllers del Core
public record IntegrationMuestraDto(int? MuestraId, int OrdenId, string Tipo, string CodigoBarra, DateTime? FechaToma);

public record IntegrationOrdenItemDto(int PruebaId, decimal Precio);
public record IntegrationOrdenCrearRequest(int PacienteId, int UsuarioId, List<IntegrationOrdenItemDto> Items);
public record IntegrationOrdenEstadoDto(string Estado);

public record IntegrationResultadoDto(
    int? ResultadoId,
    int OrdenDetalleId,
    string? Valor,
    string? Observacion,
    int? ValidadoPor
);

public record IntegrationPruebaDto(int? PruebaId, string Codigo, string Nombre, string? Metodo, string? Unidad, string? RangoRef, decimal Precio, bool Activo);

public record IntegrationUsuarioCrearDto(string Usuario, string Nombre, string Password, string Rol);


public class IntegrationPaciente
{
    public int PacienteId { get; set; }
    public string Cedula { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Sexo { get; set; } = string.Empty;
    public DateTime FechaNac { get; set; }
    public string Telefono { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Direccion { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
}

