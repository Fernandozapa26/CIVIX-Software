import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

import { obtenerMensajeError } from '../../core/utils/http-error';
import { ParametrosTributarios } from '../cotizaciones/cotizaciones.models';
import { CotizacionesService, formatearPesos } from '../cotizaciones/cotizaciones.service';
import { formatearFecha } from '../materiales/materiales.service';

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

  /** Base mínima de retención en pesos con los valores que hay en el formulario. */
  baseMinimaPesos(): number {
    const v = this.form.getRawValue();
    return Math.round(Number(v.valorUvt) * Number(v.baseMinimaRetencionUvt));
  }

  invalido(control: { invalid: boolean; touched: boolean }): boolean {
    return control.invalid && control.touched;
  }
}
