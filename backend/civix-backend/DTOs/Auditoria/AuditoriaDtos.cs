namespace civix_backend.DTOs.Auditoria
{
    public class RegistroAuditoriaDto
    {
        public long Id { get; set; }
        public DateTime Fecha { get; set; }
        public int? UsuarioId { get; set; }
        public string? UsuarioNombre { get; set; }
        public string Accion { get; set; } = string.Empty;
        public string Entidad { get; set; } = string.Empty;
        public string? EntidadId { get; set; }
        public string? Detalle { get; set; }
        public string? DireccionIp { get; set; }
    }

    /// <summary>Página de GET /api/auditoria.</summary>
    public class PaginaAuditoriaDto
    {
        public List<RegistroAuditoriaDto> Registros { get; set; } = new();
        public int Pagina { get; set; }
        public int TamanoPagina { get; set; }
        public int Total { get; set; }
        public List<string> Entidades { get; set; } = new();
    }
}
