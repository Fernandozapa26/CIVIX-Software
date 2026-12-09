namespace civix_backend.Models;

public class Obra
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? Cliente { get; set; }
    public string? Ubicacion { get; set; }
    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFinEstimada { get; set; }
    public string Estado { get; set; } = "Planificada";
    public decimal Presupuesto { get; set; }
    public int Avance { get; set; }
    public int Personal { get; set; }

    // Campos usados por la integracion con la base de datos (modulo de Materiales)
    public DateTime? FechaCreacion { get; set; }

    // Obras archivadas: no se borran; salen de las listas y quedan en "Obras archivadas".
    public bool Archivada { get; set; }
    public DateTime? FechaArchivado { get; set; }
    public int? ArchivadaPorUsuarioId { get; set; }
}