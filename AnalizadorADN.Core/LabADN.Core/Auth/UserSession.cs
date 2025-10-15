namespace LabADN.Core.Auth;

public record UserSession(int UsuarioId, string Usuario, string Nombre, string Rol, string Token);
