import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import {
  Component, EventEmitter, OnInit, Output, inject, signal
} from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { finalize, switchMap } from 'rxjs';
import { AuthService, PATRON_CLAVE, REQUISITOS_CLAVE, Usuario } from '../auth.service';

interface FormularioUsuario {
  nombreCompleto: string;
  correo: string;
  clave: string;
  codigoPerfil: string;
  organizacion: string;
  activo: boolean;
}

function formularioVacio(): FormularioUsuario {
  return {
    nombreCompleto: '',
    correo: '',
    clave: '',
    codigoPerfil: '',
    organizacion: '',
    activo: true
  };
}

@Component({
  selector: 'app-usuarios-page',
  standalone: true,
  imports: [FormsModule],
  template: `
    <section>
      <h2>Usuarios</h2>
      <p role="alert">{{ error() }}</p>

      <button type="button" [disabled]="cargando()" (click)="nuevo()">
        Nuevo usuario
      </button>

      @if (cargando()) {
        <p>Cargando...</p>
      }

      <table>
        <thead>
          <tr>
            <th>Nombre</th>
            <th>Correo</th>
            <th>Perfil</th>
            <th>Organización</th>
            <th>Estado</th>
            <th>Acciones</th>
          </tr>
        </thead>
        <tbody>
          @for (usuario of usuarios(); track usuario.id) {
            <tr>
              <td>{{ usuario.nombreCompleto }}</td>
              <td>{{ usuario.correo }}</td>
              <td>{{ usuario.codigoPerfil }}</td>
              <td>{{ usuario.organizacion ?? '—' }}</td>
              <td>{{ usuario.activo ? 'Activo' : 'Inactivo' }}</td>
              <td>
                <button
                  type="button"
                  [disabled]="cargando()"
                  (click)="editar(usuario)">
                  Editar
                </button>
              </td>
            </tr>
          } @empty {
            @if (!cargando()) {
              <tr><td colspan="6">No hay usuarios registrados.</td></tr>
            }
          }
        </tbody>
      </table>

      @if (formularioVisible()) {
        <form #formulario="ngForm" (ngSubmit)="guardar(formulario)">
          <h3>{{ idEdicion() === null ? 'Crear usuario' : 'Editar usuario' }}</h3>
          <button
  class="usuarios-back-button"
  type="button"
  [disabled]="cargando()"
  (click)="cancelar()">
  ← Regresar a usuarios
</button>

          <label>
            Nombre completo
            <input
              name="nombreCompleto"
              [(ngModel)]="form.nombreCompleto"
              required
              minlength="3"
              maxlength="120">
          </label>

          @if (idEdicion() === null) {
            <label>
              Correo
              <input
                name="correo"
                type="email"
                [(ngModel)]="form.correo"
                required
                email
                maxlength="256">
            </label>

            <label>
              Contraseña inicial
              <input
                name="clave"
                type="password"
                [(ngModel)]="form.clave"
                required
                [pattern]="patronClave"
                maxlength="128"
                autocomplete="new-password">
            </label>
            <small>{{ requisitosClave }}</small>
          } @else {
            <p><strong>Correo:</strong> {{ correoEdicion() }}</p>
          }

          <label>
            Perfil
            <select name="codigoPerfil" [(ngModel)]="form.codigoPerfil" required>
              <option value="" disabled>Selecciona un perfil</option>
              @for (perfil of perfiles; track perfil) {
                <option [value]="perfil">{{ perfil }}</option>
              }
            </select>
          </label>

          <label>
            Organización (opcional)
            <input
              name="organizacion"
              [(ngModel)]="form.organizacion"
              maxlength="150">
          </label>

          @if (idEdicion() !== null) {
            <label>
              <input
                name="activo"
                type="checkbox"
                [(ngModel)]="form.activo">
              Cuenta activa
            </label>
          }

          <button type="submit" [disabled]="cargando()">
            Guardar
          </button>
          <button type="button" [disabled]="cargando()" (click)="cancelar()">
            Cancelar
          </button>
        </form>
      }
    </section>
  `
})
export class UsuariosPageComponent implements OnInit {
  @Output() sesionVencida = new EventEmitter<void>();

  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);

  protected readonly usuarios = signal<Usuario[]>([]);
  protected readonly error = signal('');
  protected readonly cargando = signal(false);
  protected readonly formularioVisible = signal(false);
  protected readonly idEdicion = signal<number | null>(null);
  protected readonly correoEdicion = signal('');
  protected readonly perfiles = ['ADM', 'REC', 'ING', 'GES', 'CLI'];
  protected readonly patronClave = PATRON_CLAVE;
  protected readonly requisitosClave = REQUISITOS_CLAVE;

  protected form = formularioVacio();

  ngOnInit(): void {
    this.cargar();
  }

  private cargar(): void {
    this.error.set('');
    this.cargando.set(true);

    this.http.get<Usuario[]>('/api/usuarios', {
      headers: this.auth.cabecerasAutorizacion()
    }).pipe(
      finalize(() => this.cargando.set(false))
    ).subscribe({
      next: usuarios => this.usuarios.set(usuarios),
      error: problema => this.mostrarError(problema)
    });
  }

  protected nuevo(): void {
    this.form = formularioVacio();
    this.idEdicion.set(null);
    this.correoEdicion.set('');
    this.formularioVisible.set(true);
    this.error.set('');
  }

  protected editar(usuario: Usuario): void {
    this.form = {
      nombreCompleto: usuario.nombreCompleto,
      correo: usuario.correo,
      clave: '',
      codigoPerfil: usuario.codigoPerfil,
      organizacion: usuario.organizacion ?? '',
      activo: usuario.activo
    };

    this.idEdicion.set(usuario.id);
    this.correoEdicion.set(usuario.correo);
    this.formularioVisible.set(true);
    this.error.set('');
  }

  protected cancelar(): void {
    this.formularioVisible.set(false);
    this.idEdicion.set(null);
    this.error.set('');
  }

  protected guardar(formulario: NgForm): void {
    if (formulario.invalid || this.cargando()) {
      this.error.set('Completa los campos obligatorios correctamente.');
      return;
    }

    const id = this.idEdicion();
    const opciones = {
      headers: this.auth.cabecerasAutorizacion()
    };

    const solicitud = id === null
      ? this.http.post('/api/usuarios', {
        nombreCompleto: this.form.nombreCompleto.trim(),
        correo: this.form.correo.trim(),
        clave: this.form.clave,
        codigoPerfil: this.form.codigoPerfil,
        organizacion: this.form.organizacion.trim() || null
      }, opciones)
      : this.http.put(`/api/usuarios/${id}`, {
        nombreCompleto: this.form.nombreCompleto.trim(),
        codigoPerfil: this.form.codigoPerfil,
        organizacion: this.form.organizacion.trim() || null,
        activo: this.form.activo
      }, opciones);

    this.error.set('');
    this.cargando.set(true);

    solicitud.pipe(
      switchMap(() => this.http.get<Usuario[]>('/api/usuarios', {
        headers: this.auth.cabecerasAutorizacion()
      })),
      finalize(() => this.cargando.set(false))
    ).subscribe({
      next: usuarios => {
        this.usuarios.set(usuarios);
        this.formularioVisible.set(false);
        this.idEdicion.set(null);
      },
      error: problema => this.mostrarError(problema)
    });
  }

  private mostrarError(problema: unknown): void {
    if (!(problema instanceof HttpErrorResponse)) {
      this.error.set('Ocurrió un error inesperado.');
      return;
    }

    if (problema.status === 401) {
      this.sesionVencida.emit();
      this.error.set('La sesión venció; vuelve a iniciar sesión.');
    } else if (problema.status === 403) {
      this.error.set('Solo el perfil ADM puede administrar usuarios.');
    } else if (problema.status === 409) {
      this.error.set(problema.error?.mensaje ?? 'El correo ya está registrado.');
    } else if (problema.status === 0) {
      this.error.set('No se pudo conectar con la API.');
    } else if (problema.status === 400 && problema.error?.errors) {
      const primero = Object.values<string[]>(problema.error.errors)[0]?.[0];
      this.error.set(primero ?? 'Los datos enviados no son válidos.');
    } else {
      this.error.set(problema.error?.mensaje ?? 'No se pudo guardar el usuario.');
    }
  }
}
