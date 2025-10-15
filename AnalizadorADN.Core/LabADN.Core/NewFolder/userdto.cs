namespace LabADN.Core.NewFolder
{
    public class userdto
    {
        public int UsuarioId { get; set; }
        public string Usuario { get; set; } = "";
        public string Nombre { get; set; } = "";
        public byte[] HashPassword { get; set; } = Array.Empty<byte>();
        public byte[] Salt { get; set; } = Array.Empty<byte>();
        public string Rol { get; set; } = "";
    }
}
