import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

import { CODIGO_CORREO_NO_VERIFICADO } from '../../../core/models/auth.models';
import { AuthService, RUTA_INICIO } from '../../../core/services/auth.service';
import { obtenerMensajeError } from '../../../core/utils/http-error';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './login.html',
  styleUrl: './login.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Login {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly sesionExpirada = this.route.snapshot.queryParamMap.has('sesionExpirada');
  protected readonly enviando = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = this.fb.group({
    correo: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]],
  });

  protected campoInvalido(campo: 'correo' | 'password'): boolean {
    const control = this.form.controls[campo];
    return control.invalid && control.touched;
  }

  protected enviar(): void {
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
      .login(this.form.getRawValue())
      .pipe(finalize(() => this.enviando.set(false)))
      .subscribe({
        next: () => {
          if (!this.authService.sesionVigente()) {
            this.error.set('Tu usuario no tiene un rol asignado. Contacta al administrador.');
            return;
          }

          void this.router.navigateByUrl(this.obtenerRutaDestino());
        },
        error: (error: unknown) => {
          // Contraseña correcta, pero falta verificar el correo: se pide el código.
          const cuerpo = error instanceof HttpErrorResponse ? (error.error as { codigo?: string; correo?: string } | null) : null;
          if (error instanceof HttpErrorResponse && error.status === 403 && cuerpo?.codigo === CODIGO_CORREO_NO_VERIFICADO) {
            void this.router.navigate(['/verificar-correo'], {
              queryParams: { correo: cuerpo.correo ?? this.form.controls.correo.value.trim(), reenviar: 1 },
            });
            return;
          }

          this.error.set(obtenerMensajeError(error));
        },
      });
  }

  /** Vuelve a la página que el usuario intentó abrir antes de iniciar sesión, si es interna. */
  private obtenerRutaDestino(): string {
    const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
    return returnUrl?.startsWith('/') && !returnUrl.startsWith('//') ? returnUrl : RUTA_INICIO;
  }
}
