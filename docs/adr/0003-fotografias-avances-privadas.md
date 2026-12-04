# ADR-0003 — Fotografías de avances privadas

- **Estado:** Aceptado

## Contexto

Las fotografías de los avances se guardaban en `wwwroot/uploads`, una carpeta pública: cualquier
persona con la URL podía verlas aunque no tuviera acceso a la obra.

## Opciones consideradas

1. Mantener la carpeta pública con nombres aleatorios.
2. Guardar las fotos fuera de la carpeta pública y entregarlas por un endpoint con autorización.

## Decisión

Opción 2. Las fotos se guardan en `Almacenamiento/avances` (fuera de `wwwroot` y del repositorio) y se
entregan por `GET /api/avances/imagenes/{nombre}` solo a usuarios con acceso a la obra. Se aceptan
JPG, PNG, GIF y WEBP de hasta 5 MB, con un máximo de 10 por avance.

## Consecuencias

- El frontend descarga las imágenes con el token del usuario.
- Las fotos anteriores en `wwwroot/uploads/avances` se siguen leyendo por compatibilidad.

## Trazabilidad

Módulo de Avances · PR #10 y PR #16
