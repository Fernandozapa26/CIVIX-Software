import { HttpClient, HttpParams } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

import { environment } from '../../../environments/environment';
import { obtenerMensajeError } from '../../core/utils/http-error';
import { ParametrosTributarios } from '../cotizaciones/cotizaciones.models';
import { CotizacionesService, formatearPesos } from '../cotizaciones/cotizaciones.service';
import { formatearFecha } from '../materiales/materiales.service';

type Pestana = 'parametros' | 'auditoria';

/** Registro de GET /api/auditoria. */
export interface RegistroAuditoria {
  id: number;
  fecha: string;
  usuarioId: number | null;
  usuarioNombre: string | null;
  accion: 'Crear' | 'Modificar' | 'Eliminar';
  entidad: string;
  entidadId: string | null;
  detalle: string | null;
  direccionIp: string | null;
}

interface PaginaAuditoria {
  registros: RegistroAuditoria[];
  pagina: number;
  tamanoPagina: number;
  total: number;
  entidades: string[];
}

/** Nombres legibles de las tablas que aparecen en la auditoría. */
const NOMBRES_ENTIDAD: Record<string, string> = {
  Obra: 'Obra',
  ObraUsuario: 'Asignación de obra',
  Avance: 'Avance',
  Cotizacion: 'Cotización',
  CotizacionDetalle: 'Ítem de cotización',
  Material: 'Material (catálogo)',
  ObraMaterial: 'Material de obra',
  RetiroMaterial: 'Retiro de material',
  GastoObra: 'Gasto de obra',
  PagoObra: 'Pago del cliente',
  Usuario: 'Usuario',
  UsuarioRol: 'Rol de usuario',
  ParametrosTributarios: 'Parámetros tributarios',
};

/**
 * Configuración (solo Administrador): parámetros tributarios con los que se cotiza.
 * Las tarifas cambian por ley o decreto (la UVT cada año, las tarifas de retención…),
 * por eso se actualizan aquí y no en el código. Las cotizaciones ya hechas conservan
 * los porcentajes con los que se calcularon.
 */
@Component({
  selector: 'app-configuracion',
  imports: [ReactiveFormsModule],
  templateUrl: './configuracion.html',
  styleUrl: './configuracion.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Configuracion {
  private readonly cotizacionesService = inject(CotizacionesService);
  private readonly fb = inject(FormBuilder);
  private readonly http = inject(HttpClient);

  readonly pestana = signal<Pestana>('parametros');

  // Auditoría
  readonly auditoria = signal<PaginaAuditoria | null>(null);
  readonly cargandoAuditoria = signal(false);
  readonly errorAuditoria = signal<string | null>(null);
  readonly filtros = this.fb.nonNullable.group({
    entidad: [''],
    accion: [''],
    texto: [''],
    desde: [''],
    hasta: [''],
  });

  readonly cargando = signal(true);
  readonly guardando = signal(false);
  readonly error = signal<string | null>(null);
  readonly mensajeExito = signal<string | null>(null);
  readonly parametros = signal<ParametrosTributarios | null>(null);

  readonly form = this.fb.nonNullable.group({
    porcentajeIva: [19, [Validators.required, Validators.min(0), Validators.max(30)]],
    porcentajeRetencionConstruccion: [2, [Validators.required, Validators.min(0), Validators.max(20)]],
    valorUvt: [0, [Validators.required, Validators.min(1)]],
    baseMinimaRetencionUvt: [10, [Validators.required, Validators.min(0)]],
    administracionPorDefecto: [10, [Validators.required, Validators.min(0), Validators.max(50)]],
    imprevistosPorDefecto: [5, [Validators.required, Validators.min(0), Validators.max(50)]],
    utilidadPorDefecto: [5, [Validators.required, Validators.min(0), Validators.max(50)]],
    validezDiasPorDefecto: [30, [Validators.required, Validators.min(1), Validators.max(365)]],
  });

  readonly formatearPesos = formatearPesos;
  readonly formatearFecha = formatearFecha;

  constructor() {
    this.cargar();
  }

  cargar(): void {
    this.cargando.set(true);
    this.error.set(null);

    this.cotizacionesService.obtenerParametros().subscribe({
      next: (parametros) => {
        this.parametros.set(parametros);
        this.form.reset({
          porcentajeIva: parametros.porcentajeIva,
          porcentajeRetencionConstruccion: parametros.porcentajeRetencionConstruccion,
          valorUvt: parametros.valorUvt,
          baseMinimaRetencionUvt: parametros.baseMinimaRetencionUvt,
          administracionPorDefecto: parametros.administracionPorDefecto,
          imprevistosPorDefecto: parametros.imprevistosPorDefecto,
          utilidadPorDefecto: parametros.utilidadPorDefecto,
          validezDiasPorDefecto: parametros.validezDiasPorDefecto,
        });
        this.cargando.set(false);
      },
      error: (error: unknown) => {
        this.error.set(obtenerMensajeError(error, 'No se pudieron cargar los parámetros.'));
        this.cargando.set(false);
      },
    });
  }

  guardar(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.guardando.set(true);
    this.error.set(null);
    this.mensajeExito.set(null);

    const v = this.form.getRawValue();
    this.cotizacionesService
      .actualizarParametros({
        porcentajeIva: Number(v.porcentajeIva),
        porcentajeRetencionConstruccion: Number(v.porcentajeRetencionConstruccion),
        valorUvt: Number(v.valorUvt),
        baseMinimaRetencionUvt: Number(v.baseMinimaRetencionUvt),
        administracionPorDefecto: Number(v.administracionPorDefecto),
        imprevistosPorDefecto: Number(v.imprevistosPorDefecto),
        utilidadPorDefecto: Number(v.utilidadPorDefecto),
        validezDiasPorDefecto: Number(v.validezDiasPorDefecto),
      })
      .subscribe({
        next: (parametros) => {
          this.parametros.set(parametros);
          this.guardando.set(false);
          this.mensajeExito.set(
            'Parámetros actualizados. Se aplican a las cotizaciones que se creen o editen desde ahora.',
          );
        },
        error: (error: unknown) => {
          this.guardando.set(false);
          this.error.set(obtenerMensajeError(error, 'No se pudieron guardar los parámetros.'));
        },
      });
  }

  // ---------- Auditoría ----------

  cambiarPestana(pestana: Pestana): void {
    this.pestana.set(pestana);
    if (pestana === 'auditoria' && !this.auditoria()) {
      this.cargarAuditoria(1);
    }
  }

  cargarAuditoria(pagina: number): void {
    const f = this.filtros.getRawValue();
    let params = new HttpParams().set('pagina', pagina).set('tamano', 50);
    for (const [clave, valor] of Object.entries(f)) {
      if (valor.trim()) {
        params = params.set(clave, valor.trim());
      }
    }

    this.cargandoAuditoria.set(true);
    this.errorAuditoria.set(null);

    this.http.get<PaginaAuditoria>(`${environment.apiUrl}/auditoria`, { params }).subscribe({
      next: (datos) => {
        this.auditoria.set(datos);
        this.cargandoAuditoria.set(false);
      },
      error: (error: unknown) => {
        this.errorAuditoria.set(obtenerMensajeError(error, 'No se pudo cargar la auditoría.'));
        this.cargandoAuditoria.set(false);
      },
    });
  }

  limpiarFiltros(): void {
    this.filtros.reset();
    this.cargarAuditoria(1);
  }

  totalPaginas(): number {
    const datos = this.auditoria();
    return datos ? Math.max(1, Math.ceil(datos.total / datos.tamanoPagina)) : 1;
  }

  nombreEntidad(entidad: string): string {
    return NOMBRES_ENTIDAD[entidad] ?? entidad;
  }

  claseAccion(accion: string): string {
    switch (accion) {
      case 'Crear':
        return 'cx-chip cx-chip--success';
      case 'Eliminar':
        return 'cx-chip cx-chip--danger';
      default:
        return 'cx-chip cx-chip--info';
    }
  }

  /** Base mínima de retención en pesos con los valores que hay en el formulario. */
  baseMinimaPesos(): number {
    const v = this.form.getRawValue();
    return Math.round(Number(v.valorUvt) * Number(v.baseMinimaRetencionUvt));
  }

  invalido(control: { invalid: boolean; touched: boolean }): boolean {
    return control.invalid && control.touched;
  }
}
