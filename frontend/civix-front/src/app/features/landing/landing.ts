import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

import { environment } from '../../../environments/environment';
import { obtenerMensajeError } from '../../core/utils/http-error';

export const CORREO_CONTACTO = 'civixproyecto@gmail.com';

@Component({
  selector: 'app-landing',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './landing.html',
  styleUrl: './landing.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Landing {
  protected readonly correoContacto = CORREO_CONTACTO;
  protected readonly anioActual = new Date().getFullYear();

  private readonly fb = new FormBuilder();
  private readonly http = inject(HttpClient);

  protected readonly enviando = signal(false);
  protected readonly estadoEnvio = signal<{ tipo: 'ok' | 'error'; texto: string } | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    nombre: ['', [Validators.required, Validators.minLength(2)]],
    correo: ['', [Validators.required, Validators.email]],
    mensaje: ['', [Validators.required, Validators.minLength(10)]],
  });

  protected enviarContacto(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.estadoEnvio.set(null);
      return;
    }

    if (this.enviando()) {
      return;
    }

    this.enviando.set(true);
    this.estadoEnvio.set(null);

    const { nombre, correo, mensaje } = this.form.getRawValue();

    this.http
      .post<{ mensaje: string }>(`${environment.apiUrl}/contacto`, { nombre, correo, mensaje })
      .pipe(finalize(() => this.enviando.set(false)))
      .subscribe({
        next: (respuesta) => {
          this.estadoEnvio.set({
            tipo: 'ok',
            texto: respuesta?.mensaje ?? 'Tu mensaje se envió correctamente. Gracias por escribirnos.',
          });
          this.form.reset();
        },
        error: (error: unknown) => {
          this.estadoEnvio.set({
            tipo: 'error',
            texto: obtenerMensajeError(
              error,
              `No se pudo enviar el mensaje. Intenta de nuevo o escríbenos a ${CORREO_CONTACTO}.`,
            ),
          });
        },
      });
  }

  protected irA(id: string): void {
    document.getElementById(id)?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }
}
