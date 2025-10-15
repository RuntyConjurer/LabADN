namespace LabADN.Core.Domain;

public class Paciente
{
    public int PacienteId { get; set; }
    public string? Cedula { get; set; }
    public string Nombres { get; set; } = default!;
    public string Apellidos { get; set; } = default!;
    public string Sexo { get; set; } = default!;   // "M" | "F"
    public DateTime? FechaNac { get; set; }
    public string? Telefono { get; set; }
    public string? Email { get; set; }
    public string? Direccion { get; set; }
    public bool Activo { get; set; }
}
