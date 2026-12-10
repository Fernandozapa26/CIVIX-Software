# Changelog

Todos los cambios relevantes de CIVIX se registran en este archivo.
El formato sigue [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) y el proyecto usa
[versionado semántico](https://semver.org/). Entre paréntesis se indica el Pull Request (PR).

## [Unreleased]

### Added
- Finanzas de obra (`/app/finanzas`): gastos de mano de obra, equipos, transporte, subcontratos y otros con proveedor
  (NIT validado con dígito de verificación), número de factura o recibo, IVA y archivo de soporte; pagos del cliente
  (anticipo, abonos y pago final); resumen con presupuesto, ejecutado, saldo, contrato, cobrado, cartera, flujo de caja,
  ejecutado por categoría y semáforo que compara el gasto con el avance físico. Script `010_gastos_pagos_obra.sql`.
- Liquidación de cotizaciones con AIU e IVA: en "Obra con AIU" el IVA se calcula sobre la utilidad (Decreto 1372 de 1992,
  art. 3) y en "Suministro o servicio" sobre todo el valor; retención en la fuente estimada, valor neto, validez y
  forma de pago. El PDF muestra el desglose, las condiciones y los espacios de firma. Script `011_parametros_tributarios_aiu.sql`.
- Configuración (solo Administrador): parámetros tributarios (IVA, retención, UVT, AIU sugerido) y auditoría.
- Verificación del correo con código de 6 dígitos al registrarse; se rechazan correos desechables.
  Tipo y número de documento (CC, NIT, CE, PAS) y teléfono del usuario. Script `012_verificacion_correo_documento.sql`.
- Auditoría automática de creaciones, modificaciones y eliminaciones con usuario, fecha e IP. Script `013_auditoria.sql`.
- Datos de demostración realistas: `database/scripts/opcional/datos_demostracion.sql`.
- ADR-0005 (control financiero y tributario) y ADR-0006 (verificación del correo y auditoría).
- Documento soporte para gastos sin factura: en Finanzas, la casilla "El proveedor no entregó factura" hace que la API
  genere el número con un consecutivo anual (`DS-AAAA-NNNN`) que no se repite, no se reutiliza aunque se elimine el gasto
  y no se puede editar. El formato `DS-` queda reservado. Script `014_documento_soporte.sql`.
- Registro público: campos de tipo y número de documento (CC, NIT, CE o pasaporte).
- Manual técnico: configuración del correo SMTP en Azure App Service con variables de entorno.

### Changed
- Al aprobar una cotización, el presupuesto de la obra es el de costos (costo directo + administración + imprevistos);
  el total con IVA queda como valor del contrato.
- El saldo del módulo de Materiales también descuenta los demás gastos de la obra.
- Una obra archivada con gastos o pagos no se puede eliminar definitivamente.
- El registro público exige tipo y número de documento (el NIT se valida con su dígito de verificación) y rechaza un
  documento que ya pertenece a otra cuenta. Las cuentas que crea un Administrador pueden quedar sin documento.

### Removed
- Controlador de ejemplo `WeatherForecast` de la plantilla de .NET.

## [1.1.0] - 2026-12-09

### Added
- Obras archivadas: el botón Eliminar de una obra la pasa a la sección "Obras archivadas" en lugar de borrarla. La obra conserva su historial, sale de las listas, del inicio y de los selectores, y se puede restaurar. Desde Archivadas se puede eliminar definitivamente una obra sin historial. Endpoints `POST /api/obras/{id}/archivar`, `POST /api/obras/{id}/restaurar` y `GET /api/obras?archivadas=true`; script `database/scripts/009_obras_archivadas.sql` (#38).
- Cuando el avance de una obra llega al 100 %, la obra pasa automáticamente a "Finalizada"; si después baja del 100 % (se corrige o elimina el último avance), vuelve a "En ejecución" (#36).
- Scripts de verificación en `scripts/verificacion`: medición de tiempos de respuesta (RNF-008) y prueba de
  respaldo y restauración en una base aparte (DAT-06), con informes en `docs/evidence/resultados` (#28).
- Evidencia EVR-017 (RNF-008: máximo 96,7 ms en 8 consultas) y EVR-018 (restauración con 11 de 11 tablas iguales) (#28).
- Control financiero de materiales: precio unitario de referencia en el catálogo y precio de cada compra
  al registrar un material en una obra (se sugiere el del catálogo). El costo (cantidad × precio) se resta
  del presupuesto de la obra desde que el material se pide; la pantalla de Materiales muestra presupuesto,
  ejecutado y saldo, y advierte cuando un registro supera el presupuesto sin impedir guardarlo.
  Script `database/scripts/007_precios_materiales.sql`, endpoint
  `GET /api/obras/{obraId}/materiales/resumen-financiero` y ADR-0004.

### Changed
- Los avances de una misma obra se acumulan: el avance de la obra es la suma de lo que aporta cada avance, con tope de 100 %. La API rechaza un avance que haga pasar la obra del 100 % e indica cuánto puede aportar como máximo. Script `database/scripts/008_avance_acumulado.sql` para recalcular las obras existentes (#37).
- Las tarjetas de Obras ya no muestran el personal; el dato sigue en el detalle y en el formulario (#32).

### Fixed
- Cuando una obra no se puede eliminar, el motivo se muestra dentro de la ventana de confirmación en lugar de arriba de la página (#35).
- Al no poder eliminar una obra, el mensaje dice exactamente qué la bloquea (avances, materiales, cotización o retiros recibidos de otra obra) (#33).

### Removed
- Se quitó del encabezado el botón de notificaciones, que estaba deshabilitado y no tenía función (#34).

## [1.0.1] - 2026-12-05

### Added
- Licencia MIT (`LICENSE`), este `CHANGELOG.md` y política de seguridad (`SECURITY.md`) (#23).
- Pipeline de integración continua en GitHub Actions: compilación del backend, instalación desde
  lockfile, compilación y pruebas del frontend y auditoría de dependencias (#23).
- Plantillas de Pull Request y de issues (historia de usuario y defecto) (#23).
- ADR-0002 (la aprobación de una cotización crea la obra) y ADR-0003 (fotografías de avances privadas) (#23).
- Índice de evidencias en `docs/evidence` (#23).
- Catálogo de endpoints de la API en `docs/api` y diagrama fuente del modelo de datos en Mermaid
  (`database/diagrams/modelo-datos.md`) (#23).
- Pruebas automatizadas del backend (`backend/civix-backend.Tests`, xUnit con SQLite en memoria):
  cotizaciones y su aprobación, obras y acceso por obra, materiales y retiros de bodega,
  autenticación y hash de contraseñas, administración de usuarios y roles exigidos por los controladores (#24).
- Paso `dotnet test` en el pipeline de integración continua (#24).
- Linter del frontend con ESLint y angular-eslint 21 (`npm run lint`), con reglas de accesibilidad
  para plantillas, y paso de lint en el pipeline (#26).
- Índice de la documentación del proyecto en `docs/README.md` (#27).
- Verificación de salud `GET /health` con comprobación de la base de datos (#27).
- Script opcional `database/scripts/opcional/usuario_aplicacion.sql` con un login de mínimo privilegio para la API (#27).
- Documento de ambientes `docs/08-manual-tecnico/AMBIENTES.md` (#27).

### Changed
- README: responsables por módulo según el historial de Git, licencia y enlaces a la documentación (#23).
- ADR-0001 actualizado con las decisiones técnicas confirmadas (#23).
- Índice de evidencias con códigos EVR para no confundirlos con las evidencias EV del Plan de Calidad (#27).
- CONTRIBUTING.md con la estrategia real de ramas, la aprobación obligatoria y el pipeline (#27).
- La compilación de producción del frontend lee la URL de la API de `config.js` en tiempo de ejecución; ya no queda fija en localhost (#27).
- Logs de consola en una línea con fecha y hora (#27).

### Fixed
- Contraste del texto secundario en los temas claro y oscuro, con relación mínima de 4,5:1 (WCAG AA) (#22).
- Errores encontrados por el linter: importación sin uso, función vacía sin justificar y tipo de arreglo (#26).
- Los fondos de las ventanas modales se cierran solo al hacer clic en el propio fondo;
  se quitaron los `stopPropagation` internos. Escape sigue cerrando la ventana desde el teclado (#26).

### Security
- Fuera de desarrollo, los errores no controlados responden 500 con un mensaje genérico, sin exponer la traza (#27).

## [1.0.0] - 2026-12-04

### Added
- Estructura del frontend en Angular y de la API en ASP.NET Core; script inicial de la base de datos.
- Autenticación con JWT, registro de usuarios y control de acceso por roles (#4).
- Materiales: catálogo, materiales por obra con estados Pedido, En bodega y Retirado, y retiros parciales (#1, #5).
- Obras y Avances con carga de fotografías; página pública (landing) (#6).
- Cotizaciones: crear, editar, anular, aprobar con creación automática de la obra y generar PDF (#7).
- Panel de inicio con resumen según el rol (#8).
- Administración de usuarios, responsable de avances y portada de obras (#9).
- Recuperación de contraseña por correo con enlace de 30 minutos (#11).
- Estilo visual unificado, gráficas en el inicio y modo oscuro (#12).
- Visor de fotografías y avance de la obra calculado automáticamente (#15).

### Changed
- Rediseño de la interfaz con sistema de diseño unificado (#9).
- Formato de moneda colombiana (es-CO) en obras y cotizaciones (#15).

### Removed
- Tarjetas de cuentas de prueba en la pantalla de inicio de sesión (#16).

### Fixed
- Validación de cantidades de materiales independiente de la configuración regional (#5).
- Acceso por obra según cliente e ingeniero responsable (#7).
- Corrimiento de un día en las fechas de obras y avances (#6).
- Títulos de las columnas numéricas del PDF de cotizaciones (#14).
- La fecha de fin de una obra no puede ser anterior a la de inicio; errores de fotos visibles en el formulario (#16).

### Security
- Fotografías de avances servidas por un endpoint protegido y fuera de la carpeta pública (#10).
- Actualización de jsPDF a 4.2.1 por vulnerabilidad crítica (#10).
- Actualización de System.Security.Cryptography.Pkcs (#13).
- Corrección de vulnerabilidades reportadas por `npm audit` y actualización de Angular 21.x (#18, #20, #21).

[Unreleased]: https://github.com/Fernandozapa26/CIVIX-Software/compare/v1.1.0...HEAD
[1.1.0]: https://github.com/Fernandozapa26/CIVIX-Software/compare/v1.0.1...v1.1.0
[1.0.1]: https://github.com/Fernandozapa26/CIVIX-Software/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/Fernandozapa26/CIVIX-Software/releases/tag/v1.0.0
