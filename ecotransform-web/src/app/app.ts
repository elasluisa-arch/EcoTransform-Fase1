import { Component, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { finalize, switchMap } from 'rxjs';
import { AuthService, REQUISITOS_CLAVE, Usuario, claveSegura } from './auth.service';
import { ProveedoresPageComponent } from './Views/proveedores-page.component';
import { CatalogoPageComponent } from './Views/catalogo-page.component';
import { ClasificacionPageComponent } from './Views/clasificacion-page.component';
import { UsuariosPageComponent } from './Views/usuarios-page.component';

@Component({
  selector: 'app-root',
  imports: [
    FormsModule,
    ProveedoresPageComponent,
    CatalogoPageComponent,
    ClasificacionPageComponent,
    UsuariosPageComponent
  ],
  templateUrl: './Views/app.html',
  styleUrl: './Views/app.css'
})
export class App {
  private readonly auth = inject(AuthService);

  protected readonly title = signal('ecotransform-web');
  protected readonly usuario = signal<Usuario | null>(null);
  protected readonly error = signal('');
  protected readonly aviso = signal('');
  protected readonly vista = signal<'login' | 'olvide' | 'restablecer'>('login');
  protected readonly cargando = signal(false);
  protected readonly seccion = signal('Inicio');
  protected readonly menuAbierto = signal(false);

  protected readonly menus: Record<string, string[]> = {
    ADM: [
      'Inicio', 'Proveedores', 'Materias primas', 'Productos',
      'Reglas de clasificación', 'Usuarios', 'Organizaciones',
      'Roles y permisos', 'Reportes', 'Mi perfil'
    ],
    REC: [
      'Inicio', 'Proveedores', 'Materias primas',
      'Reglas de clasificación', 'Recepciones', 'Lotes',
      'Clasificación', 'Inventario', 'Mi perfil'
    ],
    ING: [
      'Inicio', 'Materias primas', 'Productos',
      'Reglas de clasificación', 'Recetas', 'Simulación', 'Mi perfil'
    ],
    GES: [
      'Inicio', 'Materias primas', 'Productos',
      'Reglas de clasificación', 'Clasificación', 'Calidad',
      'Trazabilidad', 'Reportes', 'Mi perfil'
    ],
    CLI: [
      'Inicio', 'Proveedores', 'Productos', 'Resultados',
      'Trazabilidad', 'Mi perfil'
    ]
  };

  protected correo = '';
  protected clave = '';
  protected claveNueva = '';
  protected claveConfirmacion = '';
  private tokenRecuperacion = '';

  constructor() {
    const token = new URLSearchParams(window.location.search).get('token');
    if (token) {
      this.tokenRecuperacion = token;
      this.vista.set('restablecer');
      window.history.replaceState({}, '', window.location.pathname);
    }
  }

  protected mostrarVista(vista: 'login' | 'olvide' | 'restablecer'): void {
    this.vista.set(vista);
    this.error.set('');
    this.aviso.set('');
    this.clave = '';
    this.claveNueva = '';
    this.claveConfirmacion = '';
  }

  protected solicitarRecuperacion(): void {
    if (this.cargando()) return;

    const correo = this.correo.trim();
    if (!correo) {
      this.error.set('Ingresa tu correo electrónico.');
      return;
    }

    this.error.set('');
    this.aviso.set('');
    this.cargando.set(true);

    this.auth.solicitarRecuperacion(correo).pipe(
      finalize(() => this.cargando.set(false))
    ).subscribe({
      next: () => this.aviso.set(
        'Si el correo está registrado, te enviamos un enlace para restablecer tu contraseña.'),
      error: (problema: HttpErrorResponse) => this.error.set(
        problema.status === 0
          ? 'No se pudo conectar con el servidor.'
          : 'No se pudo procesar la solicitud. Revisa el correo.')
    });
  }

  protected restablecerClave(): void {
    if (this.cargando()) return;

    if (!claveSegura(this.claveNueva)) {
      this.error.set(REQUISITOS_CLAVE);
      return;
    }

    if (this.claveNueva !== this.claveConfirmacion) {
      this.error.set('Las contraseñas no coinciden.');
      return;
    }

    this.error.set('');
    this.cargando.set(true);

    this.auth.restablecerClave(this.tokenRecuperacion, this.claveNueva).pipe(
      finalize(() => this.cargando.set(false))
    ).subscribe({
      next: () => {
        this.tokenRecuperacion = '';
        this.mostrarVista('login');
        this.aviso.set('Contraseña actualizada. Ya puedes iniciar sesión.');
      },
      error: (problema: HttpErrorResponse) => this.error.set(
        problema.status === 0
          ? 'No se pudo conectar con el servidor.'
          : problema.error?.mensaje ?? REQUISITOS_CLAVE)
    });
  }

  protected iniciarSesion(): void {
    if (this.cargando()) return;

    this.error.set('');
    this.cargando.set(true);

    this.auth.iniciarSesion(this.correo.trim(), this.clave).pipe(
      switchMap(respuesta =>
        this.auth.obtenerPerfil(respuesta.accessToken)
      ),
      finalize(() => {
        this.cargando.set(false);
        this.clave = '';
      })
    ).subscribe({
      next: perfil => this.usuario.set(perfil),
      error: (problema: HttpErrorResponse) => {
        this.auth.cerrarSesion();

        if (problema.status === 401) {
          this.error.set('No se pudo iniciar sesión. Revisa tus datos.');
        } else if (problema.status === 423) {
          this.error.set(problema.error?.mensaje ?? 'Cuenta bloqueada temporalmente.');
        } else {
          this.error.set('No se pudo conectar con el servidor.');
        }
      }
    });
  }

  protected cerrarSesion(): void {
    this.auth.cerrarSesion();
    this.usuario.set(null);
    this.clave = '';
    this.error.set('');
    this.seccion.set('Inicio');
    this.menuAbierto.set(false);
  }

  protected sesionVencida(): void {
    this.cerrarSesion();
    this.error.set('La sesión venció; vuelve a iniciar sesión.');
  }
}
