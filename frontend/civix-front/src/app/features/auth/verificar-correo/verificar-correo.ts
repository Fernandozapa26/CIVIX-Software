import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

import { AuthService, RUTA_INICIO } from '../../../core/services/auth.service';
import { obtenerMensajeError } from '../../../core/utils/http-error';

/** Segundos que hay que esperar para pedir otro código (igual que en la API). */
const ESPERA_REENVIO = 60;

/**
 * Verificación del correo: el usuario escribe el código de 6 dígitos que le llegó.
 * Si es correcto, la API devuelve la sesión y entra a CIVIX sin volver a escribir la contraseña.
 * Se llega aquí después del registro o desde el login, si la cuenta aún no está verificada.
 */
@Component({
  selector: 'app-verificar-correo',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './verificar-correo.html',
  styleUrl: './verificar-correo.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class VerificarCorreo {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly correo = this.route.snapshot.queryParamMap.get('correo') ?? '';
  protected readonly enviando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly aviso = signal<string | null>(null);
  protected readonly segundosParaReenviar = signal(ESPERA_REENVIO);

  private temporizador: ReturnType<typeof setInterval> | null = null;

  protected readonly form = this.fb.group({
    codigo: ['', [Validators.required, Validators.pattern(/^\d{6}$/)]],
  });

  constructor() {
    if (!this.correo) {
      void this.router.navigateByUrl('/registro');
      return;
    }

    // Desde el login el código anterior pudo vencer: se envía uno nuevo.
    if (this.route.snapshot.queryParamMap.has('reenviar')) {
      this.reenviar();
    } else {
      this.iniciarEspera();
    }

    this.destroyRef.onDestroy(() => this.detenerEspera());
  }

  protected campoInvalido(): boolean {
    const control = this.form.controls.codigo;
    return control.invalid && control.touched;
  }

  /** Deja solo números y máximo 6 (permite pegar el código con espacios). */
  protected limpiarCodigo(): void {
    const control = this.form.controls.codigo;
    const limpio = control.value.replace(/\D/g, '').slice(0, 6);
    if (limpio !== control.value) {
      control.setValue(limpio);
    }
  }

  protected verificar(): void {
    if (this.enviando()) {
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.enviando.set(true);
    this.error.set(null);

    this.authService
      .verificarCorreo(this.correo, this.form.controls.codigo.value)
      .pipe(finalize(() => this.enviando.set(false)))
      .subscribe({
        next: () => void this.router.navigateByUrl(RUTA_INICIO),
        error: (error: unknown) => this.error.set(obtenerMensajeError(error)),
      });
  }

  protected reenviar(): void {
    if (this.segundosParaReenviar() > 0 && this.temporizador !== null) {
      return;
    }

    this.error.set(null);
    this.authService.reenviarCodigo(this.correo).subscribe({
      next: (mensaje) => {
        this.aviso.set(mensaje);
        this.form.reset({ codigo: '' });
        this.iniciarEspera();
      },
      error: (error: unknown) => this.error.set(obtenerMensajeError(error)),
    });
  }

  private iniciarEspera(): void {
    this.detenerEspera();
    this.segundosParaReenviar.set(ESPERA_REENVIO);
    this.temporizador = setInterval(() => {
      const restantes = this.segundosParaReenviar() - 1;
      this.segundosParaReenviar.set(Math.max(restantes, 0));
      if (restantes <= 0) {
        this.detenerEspera();
      }
    }, 1000);
  }

  private detenerEspera(): void {
    if (this.temporizador !== null) {
      clearInterval(this.temporizador);
      this.temporizador = null;
    }
  }
}
