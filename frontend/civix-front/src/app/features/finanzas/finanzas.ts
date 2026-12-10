import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable, switchMap, of } from 'rxjs';

import { ROLES } from '../../core/models/auth.models';
import { AuthService } from '../../core/services/auth.service';
import { obtenerMensajeError } from '../../core/utils/http-error';
import { ObraOpcion } from '../materiales/materiales.models';
import { formatearFecha, formatearMoneda, MaterialesService } from '../materiales/materiales.service';
import {
  CATEGORIAS_GASTO,
  CategoriaGasto,
  FinanzasObra,
  GastoObra,
  GuardarGastoPayload,
  GuardarPagoPayload,
  MEDIOS_PAGO,
  MedioPago,
  PagoObra,
  Semaforo,
  TIPOS_PAGO,
  TipoPago,
} from './finanzas.models';
import { FinanzasService } from './finanzas.service';

type Pestana = 'gastos' | 'pagos';
type Panel = 'ninguno' | 'gasto' | 'pago';

/** Tasa general de IVA en Colombia, solo para el botón "Calcular IVA" (el valor real lo trae la factura). */
const TASA_IVA_GENERAL = 0.19;
const TAMANO_MAXIMO_SOPORTE = 5 * 1024 * 1024;

/**
 * Finanzas de la obra.
 * - Resumen: presupuesto, ejecutado (materiales + gastos), saldo, avance físico frente a gasto
 *   (semáforo), valor del contrato, cobrado y cartera.
 * - Gastos: mano de obra, equipos, transporte, subcontratos y otros, con número de soporte,
 *   proveedor (NIT o cédula), IVA y archivo de la factura.
 * - Pagos del cliente: anticipo, abonos y pago final.
 */
@Component({
  selector: 'app-finanzas',
  imports: [ReactiveFormsModule],
  templateUrl: './finanzas.html',
  styleUrl: './finanzas.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Finanzas {
  private readonly finanzasService = inject(FinanzasService);
  private readonly materialesService = inject(MaterialesService);
  private readonly authService = inject(AuthService);
  private readonly fb = inject(FormBuilder);

  readonly categorias = CATEGORIAS_GASTO;
  readonly tiposPago = TIPOS_PAGO;
  readonly mediosPago = MEDIOS_PAGO;
  readonly hoy = fechaHoy();

  readonly obras = signal<ObraOpcion[]>([]);
  readonly obraSeleccionadaId = signal<number | null>(null);
  readonly cargandoObras = signal(true);
  readonly errorObras = signal<string | null>(null);

  readonly datos = signal<FinanzasObra | null>(null);
  readonly cargando = signal(false);
  readonly error = signal<string | null>(null);
  readonly mensajeExito = signal<string | null>(null);
  readonly mensajeAdvertencia = signal<string | null>(null);

  readonly pestana = signal<Pestana>('gastos');
  readonly panel = signal<Panel>('ninguno');
  readonly gastoEditado = signal<GastoObra | null>(null);
  readonly pagoEditado = signal<PagoObra | null>(null);
  readonly archivoSoporte = signal<File | null>(null);
  readonly errorFormulario = signal<string | null>(null);
  readonly guardando = signal(false);
  readonly confirmarEliminar = signal<string | null>(null);
  readonly filtroCategoria = signal<CategoriaGasto | 'Todas'>('Todas');

  readonly obraSeleccionada = computed(
    () => this.obras().find((o) => o.id === this.obraSeleccionadaId()) ?? null,
  );

  readonly resumen = computed(() => this.datos()?.resumen ?? null);

  readonly gastosFiltrados = computed(() => {
    const filtro = this.filtroCategoria();
    const gastos = this.datos()?.gastos ?? [];
    return filtro === 'Todas' ? gastos : gastos.filter((g) => g.categoria === filtro);
  });

  readonly totalGastosFiltrados = computed(() =>
    this.gastosFiltrados().reduce((suma, g) => suma + g.valorTotal, 0),
  );

  /** Categorías con valor, de mayor a menor, para las barras. */
  readonly categoriasConValor = computed(() =>
    (this.resumen()?.porCategoria ?? [])
      .filter((c) => c.valor > 0)
      .sort((a, b) => b.valor - a.valor),
  );

  readonly formGasto = this.fb.nonNullable.group({
    categoria: this.fb.nonNullable.control<CategoriaGasto>('Mano de obra', Validators.required),
    concepto: ['', [Validators.required, Validators.maxLength(250)]],
    proveedorNombre: ['', [Validators.required, Validators.maxLength(150)]],
    proveedorDocumento: ['', Validators.maxLength(25)],
    numeroSoporte: ['', [Validators.required, Validators.maxLength(50)]],
    soporteInterno: [false],
    fechaGasto: [fechaHoy(), Validators.required],
    valorBase: this.fb.control<number | null>(null, [Validators.required, Validators.min(0.01)]),
    valorIva: this.fb.control<number | null>(0, [Validators.required, Validators.min(0)]),
    observacion: ['', Validators.maxLength(500)],
  });

  private readonly valoresGasto = toSignal(this.formGasto.valueChanges, {
    initialValue: this.formGasto.getRawValue(),
  });

  readonly totalFormularioGasto = computed(() => {
    const v = this.valoresGasto();
    return redondear(Number(v.valorBase ?? 0) + Number(v.valorIva ?? 0));
  });

  readonly formPago = this.fb.nonNullable.group({
    tipo: this.fb.nonNullable.control<TipoPago>('Anticipo', Validators.required),
    valor: this.fb.control<number | null>(null, [Validators.required, Validators.min(0.01)]),
    fechaPago: [fechaHoy(), Validators.required],
    medioPago: this.fb.nonNullable.control<MedioPago>('Transferencia', Validators.required),
    referencia: ['', Validators.maxLength(100)],
    observacion: ['', Validators.maxLength(500)],
  });

  readonly formatearMoneda = formatearMoneda;
  readonly formatearFecha = formatearFecha;

  constructor() {
    this.cargarObras();

    // Al marcar o desmarcar "El proveedor no entregó factura" se bloquea o libera el número del soporte.
    this.formGasto.controls.soporteInterno.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.actualizarCampoSoporte());
  }

  // ---------- Carga ----------

  cargarObras(): void {
    this.cargandoObras.set(true);
    this.errorObras.set(null);

    this.materialesService.listarObras().subscribe({
      next: (obras) => {
        this.obras.set(obras);
        this.cargandoObras.set(false);
        const primera = obras[0]?.id ?? null;
        this.obraSeleccionadaId.set(primera);
        if (primera !== null) {
          this.cargar();
        }
      },
      error: (error: unknown) => {
        this.errorObras.set(obtenerMensajeError(error, 'No se pudieron cargar las obras.'));
        this.cargandoObras.set(false);
      },
    });
  }

  seleccionarObra(valor: string): void {
    const id = Number(valor);
    this.obraSeleccionadaId.set(Number.isNaN(id) ? null : id);
    this.cerrarPanel();
    this.mensajeExito.set(null);
    this.mensajeAdvertencia.set(null);
    this.filtroCategoria.set('Todas');
    this.cargar();
  }

  cargar(): void {
    const obraId = this.obraSeleccionadaId();
    if (obraId === null) {
      return;
    }

    this.cargando.set(true);
    this.error.set(null);

    this.finanzasService.obtener(obraId).subscribe({
      next: (datos) => {
        this.datos.set(datos);
        this.cargando.set(false);
      },
      error: (error: unknown) => {
        this.error.set(obtenerMensajeError(error, 'No se pudieron cargar las finanzas de la obra.'));
        this.cargando.set(false);
      },
    });
  }

  // ---------- Paneles ----------

  abrirGasto(gasto: GastoObra | null = null): void {
    this.prepararPanel('gasto');
    this.pestana.set('gastos');
    this.gastoEditado.set(gasto);
    this.archivoSoporte.set(null);
    this.formGasto.reset({
      categoria: gasto?.categoria ?? 'Mano de obra',
      concepto: gasto?.concepto ?? '',
      proveedorNombre: gasto?.proveedorNombre ?? '',
      proveedorDocumento: gasto?.proveedorDocumento ?? '',
      numeroSoporte: gasto?.numeroSoporte ?? '',
      soporteInterno: gasto?.soporteInterno ?? false,
      fechaGasto: gasto ? gasto.fechaGasto.slice(0, 10) : fechaHoy(),
      valorBase: gasto?.valorBase ?? null,
      valorIva: gasto?.valorIva ?? 0,
      observacion: gasto?.observacion ?? '',
    });

    // El documento soporte se decide al registrar: al editar, la casilla queda fija.
    const casilla = this.formGasto.controls.soporteInterno;
    if (gasto) {
      casilla.disable();
    } else {
      casilla.enable();
    }
    this.actualizarCampoSoporte();
  }

  /**
   * Si el proveedor no entregó factura, el número lo genera CIVIX (DS-AAAA-NNNN):
   * el campo se bloquea y deja de ser obligatorio.
   */
  actualizarCampoSoporte(): void {
    const numero = this.formGasto.controls.numeroSoporte;
    if (this.formGasto.controls.soporteInterno.value) {
      if (!this.gastoEditado()) {
        numero.setValue('');
      }
      numero.disable();
    } else {
      numero.enable();
    }
  }

  abrirPago(pago: PagoObra | null = null): void {
    this.prepararPanel('pago');
    this.pestana.set('pagos');
    this.pagoEditado.set(pago);
    this.formPago.reset({
      tipo: pago?.tipo ?? (this.datos()?.pagos.length ? 'Abono' : 'Anticipo'),
      valor: pago?.valor ?? null,
      fechaPago: pago ? pago.fechaPago.slice(0, 10) : fechaHoy(),
      medioPago: pago?.medioPago ?? 'Transferencia',
      referencia: pago?.referencia ?? '',
      observacion: pago?.observacion ?? '',
    });
  }

  cerrarPanel(): void {
    this.panel.set('ninguno');
    this.gastoEditado.set(null);
    this.pagoEditado.set(null);
    this.archivoSoporte.set(null);
    this.errorFormulario.set(null);
  }

  private prepararPanel(panel: Panel): void {
    this.panel.set(panel);
    this.errorFormulario.set(null);
    this.mensajeExito.set(null);
    this.mensajeAdvertencia.set(null);
    this.confirmarEliminar.set(null);
  }

  /** IVA del 19 % sobre el valor antes de IVA (la tarifa general); se puede corregir a mano. */
  calcularIva(): void {
    const base = Number(this.formGasto.controls.valorBase.value ?? 0);
    this.formGasto.controls.valorIva.setValue(redondear(base * TASA_IVA_GENERAL));
  }

  elegirArchivo(evento: Event): void {
    const entrada = evento.target as HTMLInputElement;
    const archivo = entrada.files?.[0] ?? null;
    this.errorFormulario.set(null);

    if (archivo && archivo.size > TAMANO_MAXIMO_SOPORTE) {
      this.errorFormulario.set('El soporte supera el tamaño máximo de 5 MB.');
      entrada.value = '';
      this.archivoSoporte.set(null);
      return;
    }

    this.archivoSoporte.set(archivo);
  }

  // ---------- Guardar ----------

  guardarGasto(): void {
    const obraId = this.obraSeleccionadaId();
    if (obraId === null) {
      return;
    }

    if (this.formGasto.invalid) {
      this.formGasto.markAllAsTouched();
      return;
    }

    const v = this.formGasto.getRawValue();
    const datos: GuardarGastoPayload = {
      categoria: v.categoria,
      concepto: v.concepto.trim(),
      proveedorNombre: v.proveedorNombre.trim(),
      proveedorDocumento: v.proveedorDocumento.trim() || null,
      numeroSoporte: v.soporteInterno ? '' : v.numeroSoporte.trim(),
      soporteInterno: v.soporteInterno,
      fechaGasto: v.fechaGasto,
      valorBase: Number(v.valorBase),
      valorIva: Number(v.valorIva ?? 0),
      observacion: v.observacion.trim() || null,
    };

    const editado = this.gastoEditado();
    const archivo = this.archivoSoporte();
    const peticion: Observable<GastoObra> = editado
      ? this.finanzasService.actualizarGasto(obraId, editado.id, datos)
      : this.finanzasService.registrarGasto(obraId, datos);

    this.guardando.set(true);
    this.errorFormulario.set(null);

    peticion
      .pipe(
        // Si se eligió un archivo, se sube después de guardar el gasto.
        switchMap((gasto) =>
          archivo
            ? this.finanzasService
                .subirSoporte(obraId, gasto.id, archivo)
                .pipe(switchMap(() => of(gasto)))
            : of(gasto),
        ),
      )
      .subscribe({
        next: (gasto) => {
          this.guardando.set(false);
          this.cerrarPanel();
          this.mensajeExito.set(
            editado ? 'Gasto actualizado.' : `Se registró el gasto ${gasto.numeroSoporte}.`,
          );
          this.mensajeAdvertencia.set(gasto.advertenciaPresupuesto ?? null);
          this.cargar();
        },
        error: (error: unknown) => {
          this.guardando.set(false);
          this.errorFormulario.set(obtenerMensajeError(error, 'No se pudo guardar el gasto.'));
          // Si el gasto se guardó pero el archivo falló, la tabla debe mostrarlo igual.
          this.cargar();
        },
      });
  }

  guardarPago(): void {
    const obraId = this.obraSeleccionadaId();
    if (obraId === null) {
      return;
    }

    if (this.formPago.invalid) {
      this.formPago.markAllAsTouched();
      return;
    }

    const v = this.formPago.getRawValue();
    const datos: GuardarPagoPayload = {
      tipo: v.tipo,
      valor: Number(v.valor),
      fechaPago: v.fechaPago,
      medioPago: v.medioPago,
      referencia: v.referencia.trim() || null,
      observacion: v.observacion.trim() || null,
    };

    const editado = this.pagoEditado();
    const peticion = editado
      ? this.finanzasService.actualizarPago(obraId, editado.id, datos)
      : this.finanzasService.registrarPago(obraId, datos);

    this.guardando.set(true);
    this.errorFormulario.set(null);

    peticion.subscribe({
      next: (pago) => {
        this.guardando.set(false);
        this.cerrarPanel();
        this.mensajeExito.set(
          editado ? 'Pago actualizado.' : `Se registró el ${pago.tipo.toLowerCase()} de ${formatearMoneda(pago.valor)}.`,
        );
        this.cargar();
      },
      error: (error: unknown) => {
        this.guardando.set(false);
        this.errorFormulario.set(obtenerMensajeError(error, 'No se pudo guardar el pago.'));
      },
    });
  }

  // ---------- Eliminar y descargar ----------

  pedirEliminar(clave: string): void {
    this.cerrarPanel();
    this.confirmarEliminar.set(clave);
  }

  eliminarGasto(gasto: GastoObra): void {
    const obraId = this.obraSeleccionadaId();
    if (obraId === null) {
      return;
    }

    this.guardando.set(true);
    this.finanzasService.eliminarGasto(obraId, gasto.id).subscribe({
      next: () => {
        this.guardando.set(false);
        this.confirmarEliminar.set(null);
        this.mensajeExito.set(`Se eliminó el gasto ${gasto.numeroSoporte}.`);
        this.cargar();
      },
      error: (error: unknown) => {
        this.guardando.set(false);
        this.confirmarEliminar.set(null);
        this.error.set(obtenerMensajeError(error, 'No se pudo eliminar el gasto.'));
      },
    });
  }

  eliminarPago(pago: PagoObra): void {
    const obraId = this.obraSeleccionadaId();
    if (obraId === null) {
      return;
    }

    this.guardando.set(true);
    this.finanzasService.eliminarPago(obraId, pago.id).subscribe({
      next: () => {
        this.guardando.set(false);
        this.confirmarEliminar.set(null);
        this.mensajeExito.set('Pago eliminado.');
        this.cargar();
      },
      error: (error: unknown) => {
        this.guardando.set(false);
        this.confirmarEliminar.set(null);
        this.error.set(obtenerMensajeError(error, 'No se pudo eliminar el pago.'));
      },
    });
  }

  verSoporte(gasto: GastoObra): void {
    const obraId = this.obraSeleccionadaId();
    if (obraId === null) {
      return;
    }

    this.finanzasService.descargarSoporte(obraId, gasto.id).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        window.open(url, '_blank', 'noopener');
        // Se libera la URL después de que la pestaña la abra.
        setTimeout(() => URL.revokeObjectURL(url), 60_000);
      },
      error: (error: unknown) => {
        this.error.set(obtenerMensajeError(error, 'No se pudo abrir el soporte.'));
      },
    });
  }

  // ---------- Ayudas para la plantilla ----------

  /** Quien registró el gasto o pago, o un administrador, puede editarlo o eliminarlo. */
  puedeModificar(registradoPorUsuarioId: number): boolean {
    return (
      this.authService.tieneAlgunRol([ROLES.administrador]) ||
      this.authService.usuario()?.usuarioId === registradoPorUsuarioId
    );
  }

  claseSemaforo(semaforo: Semaforo): string {
    switch (semaforo) {
      case 'Sobrecosto':
        return 'semaforo semaforo--rojo';
      case 'En riesgo':
        return 'semaforo semaforo--amarillo';
      case 'Dentro del presupuesto':
        return 'semaforo semaforo--verde';
      default:
        return 'semaforo';
    }
  }

  iconoSemaforo(semaforo: Semaforo): string {
    switch (semaforo) {
      case 'Sobrecosto':
        return 'bi-exclamation-octagon';
      case 'En riesgo':
        return 'bi-exclamation-triangle';
      case 'Dentro del presupuesto':
        return 'bi-check-circle';
      default:
        return 'bi-info-circle';
    }
  }

  porcentajeBarra(valor: number): number {
    return Math.max(0, Math.min(100, valor));
  }

  invalido(control: { invalid: boolean; touched: boolean }): boolean {
    return control.invalid && control.touched;
  }
}

function fechaHoy(): string {
  const fecha = new Date();
  const mes = String(fecha.getMonth() + 1).padStart(2, '0');
  const dia = String(fecha.getDate()).padStart(2, '0');
  return `${fecha.getFullYear()}-${mes}-${dia}`;
}

function redondear(valor: number): number {
  return Math.round((valor + Number.EPSILON) * 100) / 100;
}
