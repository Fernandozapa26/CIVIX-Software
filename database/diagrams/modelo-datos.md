# Modelo de datos — CIVIX v1.0

Diagrama fuente en Mermaid (GitHub lo dibuja automáticamente). Refleja el esquema que dejan los scripts
`001`, `004`, `005`, `006` y `007` de `database/scripts`. Solo se muestran llaves y columnas principales.

```mermaid
erDiagram
    Usuarios ||--o{ UsuariosRoles : tiene
    Roles ||--o{ UsuariosRoles : asigna
    Obras ||--o{ ObraUsuarios : "da acceso"
    Usuarios ||--o{ ObraUsuarios : participa
    Obras ||--o{ AvancesObra : registra
    Usuarios ||--o{ AvancesObra : "registrado por"
    Materiales ||--o{ ObraMateriales : "se usa en"
    Obras ||--o{ ObraMateriales : contiene
    Usuarios ||--o{ ObraMateriales : "registrado por"
    Cotizaciones |o--o{ ObraMateriales : origina
    ObraMateriales ||--o{ RetirosMaterial : "se retira en"
    Obras |o--o{ RetirosMaterial : "obra destino"
    Usuarios ||--o{ RetirosMaterial : "registrado por"
    Cotizaciones ||--o{ CotizacionDetalles : incluye
    Obras |o--o{ Cotizaciones : "creada al aprobar"
    Usuarios ||--o{ Cotizaciones : "cliente / creada por / decidida por"

    Usuarios {
        int Id PK
        nvarchar Correo UK
        nvarchar PasswordHash
        bit Activo
    }
    Roles {
        int Id PK
        nvarchar Nombre UK
    }
    UsuariosRoles {
        int UsuarioId FK
        int RolId FK
    }
    Obras {
        int Id PK
        nvarchar Estado
        date FechaInicio
        date FechaFinEstimada
        decimal Presupuesto
        int Avance
    }
    ObraUsuarios {
        int ObraId FK
        int UsuarioId FK
        bit Activo
    }
    AvancesObra {
        int Id PK
        int ObraId FK
        int RegistradoPorUsuarioId FK
        int PorcentajeAvance
        nvarchar Imagenes
    }
    Materiales {
        int Id PK
        decimal PrecioUnitario
        bit Activo
    }
    ObraMateriales {
        int Id PK
        int ObraId FK
        int MaterialId FK
        int CotizacionId FK
        decimal Cantidad
        decimal PrecioUnitario
        nvarchar Estado
    }
    RetirosMaterial {
        int Id PK
        int ObraMaterialId FK
        int ObraDestinoId FK
        int RegistradoPorUsuarioId FK
    }
    Cotizaciones {
        int Id PK
        nvarchar Numero UK
        int ClienteId FK
        int ObraId FK
        int CreadoPorUsuarioId FK
        int DecididaPorUsuarioId FK
        nvarchar Estado
        decimal Total
        bit Activo
    }
    CotizacionDetalles {
        int Id PK
        int CotizacionId FK
        decimal Cantidad
        decimal PrecioUnitario
    }
```

## Reglas del esquema

- `CK_Obras_Fechas`: la fecha de fin estimada no puede ser anterior a la de inicio.
- `CK_AvancesObra_Porcentaje`: el porcentaje de avance está entre 0 y 100.
- `CK_ObraMateriales_Cantidad` y `CK_CotizacionDetalles_Cantidad`: cantidades mayores que cero.
- `CK_Cotizaciones_Total`, `CK_CotizacionDetalles_Precio`, `CK_Materiales_PrecioUnitario` y
  `CK_ObraMateriales_PrecioUnitario`: valores no negativos.
- Borrado lógico con la columna `Activo` en Usuarios, Materiales, Cotizaciones y ObraUsuarios.
