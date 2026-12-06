/**
 * Configuración del frontend para PRODUCCIÓN (ng build).
 * Reemplaza a environment.ts gracias a "fileReplacements" en angular.json.
 *
 * La URL de la API no queda fija en el código compilado: se lee de public/config.js, un archivo
 * que se puede editar en el servidor después de compilar (ver docs/08-manual-tecnico/AMBIENTES.md).
 * Si config.js no define apiUrl, se usa "/api" en el mismo dominio del frontend (proxy inverso).
 */
interface ConfiguracionCivix {
  apiUrl?: string;
}

const configuracion = (globalThis as { __CIVIX_CONFIG__?: ConfiguracionCivix }).__CIVIX_CONFIG__;

export const environment = {
  apiUrl: configuracion?.apiUrl?.trim() || '/api',
};
