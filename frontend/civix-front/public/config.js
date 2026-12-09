/*
 * Configuración en tiempo de ejecución de CIVIX (solo la usa la compilación de producción).
 * Edita apiUrl en el servidor donde se publique el frontend; no hace falta volver a compilar.
 *   - Vacío o sin definir: se usa "/api" en el mismo dominio (API detrás de un proxy inverso).
 *   - Ejemplo con la API en otro dominio: 'https://api.ejemplo.com/api'
 * En desarrollo (ng serve) se usa src/environments/environment.ts y este archivo no tiene efecto.
 */
window.__CIVIX_CONFIG__ = {
  apiUrl: 'https://civix-api-esdue0ckhrb9ecdb.brazilsouth-01.azurewebsites.net/api',
};
