import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Observable, forkJoin } from 'rxjs';
import { AsyncPipe } from '@angular/common';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators,
} from '@angular/forms';

import { AuthService } from '../../core/services/auth.service';
import { claseEstadoObra, obraDetenida } from '../../core/utils/estados';
import { AnilloProgreso } from '../../shared/graficas/anillo-progreso';
import { ImagenProtegidaPipe } from '../../core/pipes/imagen-protegida.pipe';
import { obtenerMensajeError } from '../../core/utils/http-error';
import { MaterialesService } from '../materiales/materiales.service';
import { ResumenFinancieroObra } from '../materiales/materiales.models';
import { ObrasService } from './obras.service';
import { Obra, ObraPayload, UsuarioOpcion } from './obra.model';

/**
 * La fecha de fin estimada no puede ser anterior a la fecha de inicio
 * (la API aplica la misma regla y la base de datos tiene CK_Obras_Fechas).
 */
const validarFechas: ValidatorFn = (grupo: AbstractControl): ValidationErrors | null => {
  const inicio = grupo.get('fechaInicio')?.value as string;
  const fin = grupo.get('fechaFinEstimada')?.value as string;
  // Las fechas vienen como 'AAAA-MM-DD', así que se pueden comparar como texto
  return inicio && fin && fin < inicio ? { fechasInvalidas: true } : null;
};

@Component({
  selector: 'app-obras',
  imports: [ReactiveFormsModule, AsyncPipe, ImagenProtegidaPipe, AnilloProgreso],
  templateUrl: './obras.html',
  styleUrl: './obras.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(document:keydown.escape)': 'cerrarVentanas()',
  },
})
export class Obras implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly service = inject(ObrasService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);
  private readonly materialesService = inject(MaterialesService);

  /** El Cliente solo consulta: no ve los botones de crear, editar ni eliminar. */
  protected readonly puedeGestionar = computed(() => !this.auth.esSoloLectura());

  protected readonly clientes = signal<UsuarioOpcion[]>([]);
  protected readonly ingenieros = signal<UsuarioOpcion[]>([]);

  protected readonly obras = signal<Obra[]>([]);
  /** Obras de la sección "Obras archivadas" (no se borran: se pueden restaurar). */
  protected readonly archivadas = signal<Obra[]>([]);
  /** Lista que se está viendo: obras activas o archivadas. */
  protected readonly vista = signal<'activas' | 'archivadas'>('activas');
  /** Mensaje de confirmación (por ejemplo, "Se archivó la obra…"). */
  protected readonly aviso = signal<string | null>(null);
  protected readonly cargando = signal(false);
  protected readonly error = signal<string | null>(null);
  /** Error devuelto por la API al guardar; se muestra dentro de la ventana del formulario. */
  protected readonly errorFormulario = signal<string | null>(null);
  protected readonly editandoId = signal<number | null>(null);
  protected readonly mostrarFormulario = signal(false);
  protected readonly busqueda = signal('');
  protected readonly filtro = signal('Todas');

  /** Filtros por estado que se muestran como pestañas. */
  protected readonly filtros = ['Todas', 'En ejecución', 'En planeación', 'Finalizada'] as const;

  /** Obra abierta en la ventana de detalle y obra pendiente de confirmar su eliminación. */
  protected readonly obraDetalle = signal<Obra | null>(null);
  /**
   * Control de presupuesto de la obra abierta en el detalle (ADR-0004): presupuesto, costo
   * ejecutado en materiales y saldo. Solo Administrador e Ingeniero; el Cliente no lo ve.
   */
  protected readonly resumenFinanciero = signal<ResumenFinancieroObra | null>(null);
  protected readonly cargandoResumen = signal(false);
  protected readonly errorResumen = signal<string | null>(null);
  protected readonly obraAEliminar = signal<Obra | null>(null);
  /** Obra pendiente de confirmar que se archive. */
  protected readonly obraAArchivar = signal<Obra | null>(null);
  protected readonly archivando = signal(false);
  /** Motivo por el que la API no dejó eliminar la obra; se muestra dentro de la ventana de confirmación. */
  protected readonly errorEliminar = signal<string | null>(null);
  protected readonly eliminando = signal(false);
  protected readonly guardando = signal(false);

  protected readonly claseEstadoObra = claseEstadoObra;
  protected readonly obraDetenida = obraDetenida;

  /** Cantidad de obras por pestaña de filtro (para mostrarla junto al nombre). */
  protected readonly conteoPorFiltro = computed(() => {
    const obras = this.obras();
    const conteo: Record<string, number> = { Todas: obras.length };
    for (const filtro of this.filtros) {
      if (filtro !== 'Todas') {
        conteo[filtro] = obras.filter((o) => o.estado === filtro).length;
      }
    }
    return conteo;
  });

  protected readonly obrasFiltradas = computed(() => {
    const term = this.busqueda().trim().toLowerCase();
    const enArchivadas = this.vista() === 'archivadas';
    // En "Obras archivadas" no se filtra por estado: se muestran todas las archivadas.
    const filtro = enArchivadas ? 'Todas' : this.filtro();
    return (enArchivadas ? this.archivadas() : this.obras()).filter((o) => {
      const matchFiltro =
        filtro === 'Todas' ||
        (filtro === 'En ejecución' && o.estado === 'En ejecución') ||
        (filtro === 'En planeación' && o.estado === 'En planeación') ||
        (filtro === 'Finalizada' && o.estado === 'Finalizada');
      const matchBusqueda =
        term === '' ||
        o.nombre.toLowerCase().includes(term) ||
        (o.clienteNombre ?? o.cliente ?? '').toLowerCase().includes(term) ||
        (o.responsableNombre ?? '').toLowerCase().includes(term) ||
        (o.ubicacion ?? '').toLowerCase().includes(term);
      return matchFiltro && matchBusqueda;
    });
  });

  protected readonly form = this.fb.nonNullable.group({
    nombre: ['', [Validators.required, Validators.maxLength(150)]],
    clienteId: [0, [Validators.required, Validators.min(1)]],
    responsableId: [0, [Validators.required, Validators.min(1)]],
    descripcion: [''],
    ubicacion: ['', Validators.required],
    fechaInicio: ['', Validators.required],
    fechaFinEstimada: [''],
    estado: ['En planeación', Validators.required],
    presupuesto: [0, [Validators.required, Validators.min(0)]],
    personal: [0, [Validators.required, Validators.min(0)]],
  }, { validators: validarFechas });

  ngOnInit(): void {
    this.cargar();
    if (this.puedeGestionar()) {
      this.cargarUsuarios();
    }
    this.route.queryParamMap.subscribe((params) => {
      if (params.get('nueva') === '1') {
        this.nuevaObra();
      }
    });
  }

  protected cargar(): void {
    this.cargando.set(true);
    this.error.set(null);
    forkJoin({ activas: this.service.listar(), archivadas: this.service.listar(true) }).subscribe({
      next: ({ activas, archivadas }) => {
        this.obras.set(activas);
        this.archivadas.set(archivadas);
        this.cargando.set(false);
      },
      error: () => {
        this.error.set('No se pudieron cargar las obras. Verifica que la API esté en ejecución.');
        this.cargando.set(false);
      },
    });
  }

  /** Clientes e ingenieros disponibles para asignar a la obra. */
  private cargarUsuarios(): void {
    this.service.listarUsuarios('Cliente').subscribe({
      next: (lista) => this.clientes.set(lista),
      error: () => this.clientes.set([]),
    });
    this.service.listarUsuarios('Ingeniero').subscribe({
      next: (lista) => this.ingenieros.set(lista),
      error: () => this.ingenieros.set([]),
    });
  }

  protected nuevaObra(): void {
    this.editandoId.set(null);
    this.form.reset({
      nombre: '',
      clienteId: 0,
      responsableId: 0,
      descripcion: '',
      ubicacion: '',
      fechaInicio: '',
      fechaFinEstimada: '',
      estado: 'En planeación',
      presupuesto: 0,
      personal: 0,
    });
    this.errorFormulario.set(null);
    this.mostrarFormulario.set(true);
  }

  protected editar(obra: Obra): void {
    this.editandoId.set(obra.id);
    this.form.reset({
      nombre: obra.nombre,
      clienteId: obra.clienteId ?? 0,
      responsableId: obra.responsableId ?? 0,
      descripcion: obra.descripcion ?? '',
      ubicacion: obra.ubicacion ?? '',
      fechaInicio: obra.fechaInicio?.slice(0, 10) ?? '',
      fechaFinEstimada: obra.fechaFinEstimada?.slice(0, 10) ?? '',
      estado: obra.estado,
      presupuesto: obra.presupuesto,
      personal: obra.personal,
    });
    this.errorFormulario.set(null);
    this.mostrarFormulario.set(true);
  }


  /** True cuando el campo no es válido y el usuario ya lo tocó (para mostrar el mensaje). */
  protected invalido(control: AbstractControl): boolean {
    return control.invalid && control.touched;
  }

  /** True cuando la fecha de fin es anterior a la de inicio y el usuario ya tocó la fecha de fin. */
  protected fechasInvalidas(): boolean {
    const fin = this.form.controls.fechaFinEstimada;
    return this.form.hasError('fechasInvalidas') && (fin.touched || fin.dirty);
  }

  protected verDetalle(obra: Obra): void {
    this.obraDetalle.set(obra);
    this.resumenFinanciero.set(null);
    this.errorResumen.set(null);
    if (this.puedeGestionar() && !obra.archivada) {
      this.cargarResumenFinanciero(obra.id);
    }
  }

  /** Saldo del presupuesto: se calcula en la API con el costo de los materiales registrados. */
  private cargarResumenFinanciero(obraId: number): void {
    this.cargandoResumen.set(true);
    this.materialesService.obtenerResumenFinanciero(obraId).subscribe({
      next: (resumen) => {
        // Si el usuario ya abrió otra obra, se descarta la respuesta anterior.
        if (this.obraDetalle()?.id !== obraId) return;
        this.resumenFinanciero.set(resumen);
        this.cargandoResumen.set(false);
      },
      error: (err: unknown) => {
        if (this.obraDetalle()?.id !== obraId) return;
        this.errorResumen.set(obtenerMensajeError(err, 'No se pudo calcular el saldo del presupuesto.'));
        this.cargandoResumen.set(false);
      },
    });
  }

  /** Lleva a Cotizaciones mostrando solo la cotización aprobada que dio origen a la obra. */
  protected verCotizacion(numero: string): void {
    this.obraDetalle.set(null);
    this.router.navigate(['/app/cotizaciones'], { queryParams: { buscar: numero } });
  }

  /** Desde la ventana de detalle se puede pasar directamente a editar. */
  protected editarDesdeDetalle(obra: Obra): void {
    this.obraDetalle.set(null);
    this.editar(obra);
  }

  /** Cambia entre obras activas y "Obras archivadas". */
  protected cambiarVista(vista: 'activas' | 'archivadas'): void {
    this.vista.set(vista);
    this.aviso.set(null);
  }

  /** Abre la ventana de confirmación antes de archivar. */
  protected archivar(obra: Obra): void {
    this.obraDetalle.set(null);
    this.aviso.set(null);
    this.obraAArchivar.set(obra);
  }

  protected confirmarArchivo(): void {
    const obra = this.obraAArchivar();
    if (!obra) return;

    this.archivando.set(true);
    this.service.archivar(obra.id).subscribe({
      next: () => {
        this.archivando.set(false);
        this.obraAArchivar.set(null);
        this.aviso.set(`Se archivó "${obra.nombre}". La encuentras en Obras archivadas y la puedes restaurar.`);
        this.cargar();
      },
      error: (err: unknown) => {
        this.archivando.set(false);
        this.obraAArchivar.set(null);
        this.error.set(obtenerMensajeError(err, 'No se pudo archivar la obra.'));
      },
    });
  }

  protected restaurar(obra: Obra): void {
    this.aviso.set(null);
    this.service.restaurar(obra.id).subscribe({
      next: () => {
        this.aviso.set(`Se restauró "${obra.nombre}". Volvió a la lista de obras.`);
        this.cargar();
      },
      error: (err: unknown) => this.error.set(obtenerMensajeError(err, 'No se pudo restaurar la obra.')),
    });
  }

  /** Escape cierra la ventana que esté abierta, empezando por la de más arriba. */
  protected cerrarVentanas(): void {
    if (this.obraAArchivar()) {
      this.obraAArchivar.set(null);
    } else if (this.obraAEliminar()) {
      this.obraAEliminar.set(null);
    } else if (this.obraDetalle()) {
      this.obraDetalle.set(null);
    } else if (this.mostrarFormulario()) {
      this.cancelar();
    }
  }

  protected cancelar(): void {
    this.mostrarFormulario.set(false);
    this.editandoId.set(null);
    this.router.navigate(['/app/obras']);
  }

  protected guardar(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const payload: ObraPayload = {
      nombre: value.nombre,
      clienteId: Number(value.clienteId),
      responsableId: Number(value.responsableId),
      descripcion: value.descripcion || null,
      ubicacion: value.ubicacion || null,
      fechaInicio: value.fechaInicio || null,
      fechaFinEstimada: value.fechaFinEstimada || null,
      estado: value.estado,
      presupuesto: value.presupuesto,
      personal: value.personal,
    };

    const id = this.editandoId();
    const request$ = (
      id === null
        ? this.service.crear(payload)
        : this.service.actualizar(id, payload)
    ) as Observable<unknown>;

    this.guardando.set(true);

    request$.subscribe({
      next: () => {
        this.guardando.set(false);
        this.mostrarFormulario.set(false);
        this.editandoId.set(null);
        this.router.navigate(['/app/obras']);
        this.cargar();
      },
      error: (err: unknown) => {
        this.guardando.set(false);
        // Se muestra dentro de la ventana para que el usuario lo vea sin cerrarla
        this.errorFormulario.set(obtenerMensajeError(err, 'No se pudo guardar la obra.'));
      },
    });
  }

  /** Avance actual de la obra que se está editando (solo lectura; lo calcula el sistema). */
  protected readonly avanceEnEdicion = computed(() => {
    const id = this.editandoId();
    return id === null ? 0 : (this.obras().find((o) => o.id === id)?.avance ?? 0);
  });

  /** Formato de pesos colombianos: $ 7.877.881 (punto de miles, sin decimales). */
  private readonly formatoPesos = new Intl.NumberFormat('es-CO', {
    style: 'currency',
    currency: 'COP',
    minimumFractionDigits: 0,
    maximumFractionDigits: 0,
  });

  protected formatearPesos(valor: number | null | undefined): string {
    return this.formatoPesos.format(valor ?? 0);
  }

  protected slug(estado: string): string {
    return estado
      .toLowerCase()
      .normalize('NFD')
      .replace(/[\u0300-\u036f]/g, '')
      .replace(/\s+/g, '-');
  }

  protected estadoLabel(estado: string): string {
    const map: Record<string, string> = {
      'En ejecución': '● En ejecución',
      'En planeación': '● En planeación',
      'Finalizada': '● Finalizada',
      'Planificada': '● Planificada',
      'Pausada': '● Pausada',
    };
    return map[estado] ?? `● ${estado}`;
  }

  /** Abre la ventana de confirmación antes de eliminar. */
  protected eliminar(obra: Obra): void {
    this.obraDetalle.set(null);
    this.errorEliminar.set(null);
    this.obraAEliminar.set(obra);
  }

  protected confirmarEliminacion(): void {
    const obra = this.obraAEliminar();
    if (!obra) return;

    this.eliminando.set(true);
    this.service.eliminar(obra.id).subscribe({
      next: () => {
        this.eliminando.set(false);
        this.obraAEliminar.set(null);
        this.aviso.set(`Se eliminó definitivamente "${obra.nombre}".`);
        this.cargar();
      },
      error: (err: unknown) => {
        this.eliminando.set(false);
        // La ventana queda abierta para que el usuario lea el motivo (por ejemplo, avances o materiales registrados).
        this.errorEliminar.set(obtenerMensajeError(err, 'No se pudo eliminar la obra.'));
      },
    });
  }
}