using civix_backend.Models;

namespace civix_backend.Services
{
    /// <summary>
    /// Regla de negocio: el estado de la obra sigue a su avance físico.
    /// - Cuando el avance llega al 100 %, la obra pasa automáticamente a "Finalizada".
    /// - Si una obra que estaba al 100 % baja de ese valor (se corrige o elimina el último avance)
    ///   y seguía "Finalizada", vuelve a "En ejecución".
    /// En los demás casos el estado no se toca: lo sigue manejando el usuario desde el formulario.
    /// </summary>
    public static class EstadoObraPorAvance
    {
        public const string Finalizada = "Finalizada";
        public const string EnEjecucion = "En ejecución";
        public const int AvanceCompleto = 100;

        /// <summary>Asigna el nuevo avance a la obra y ajusta su estado según la regla.</summary>
        public static void Aplicar(Obra obra, int nuevoAvance)
        {
            var avanceAnterior = obra.Avance;
            obra.Avance = nuevoAvance;

            if (nuevoAvance >= AvanceCompleto)
            {
                obra.Estado = Finalizada;
            }
            else if (avanceAnterior >= AvanceCompleto && obra.Estado == Finalizada)
            {
                obra.Estado = EnEjecucion;
            }
        }
    }
}
