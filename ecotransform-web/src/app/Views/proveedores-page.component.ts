import { HttpErrorResponse } from '@angular/common/http';
import {
  Component, EventEmitter, Input, OnInit, Output, inject, signal
} from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { finalize, switchMap, tap } from 'rxjs';
import {
  Proveedor, ProveedorDatos, ProveedoresService
} from '../proveedores.service';

interface ProveedorFormulario {
  organizacionId: number | null;
  nombre: string;
  tipoIdentificacion: string;
  numeroIdentificacion: string;
  correo: string;
  telefono: string;
  direccion: string;
}

function formularioVacio(): ProveedorFormulario {
  return {
    organizacionId: null,
    nombre: '',
    tipoIdentificacion: '',
    numeroIdentificacion: '',
    correo: '',
    telefono: '',
    direccion: ''
  };
}

@Component({
  selector: 'app-proveedores-page',
  standalone: true,
  imports: [FormsModule],
  template: `
    <section>
      <h2>Proveedores</h2>
      <p role="alert">{{ error() }}</p>
      @if (puedeGestionar) {
        <button type="button" (click)="nuevo()">Nuevo proveedor</button>
      }

      @if (cargando()) {
        <p>Cargando...</p>
      } @else if (listaCargada()) {
        <table>
          <thead>
            <tr>
              <th>Nombre</th><th>Tipo ID</th><th>Número ID</th><th>Correo</th>
              @if (puedeGestionar) { <th>Acciones</th> }
            </tr>
          </thead>
          <tbody>
            @for (proveedor of proveedores(); track proveedor.proveedorId) {
              <tr>
                <td>{{ proveedor.nombre }}</td>
                <td>{{ proveedor.tipoIdentificacion }}</td>
                <td>{{ proveedor.numeroIdentificacion }}</td>
                <td>{{ proveedor.correo ?? '—' }}</td>
                @if (puedeGestionar) {
                  <td>
                    <button type="button" [disabled]="cargando()"
                      (click)="editar(proveedor)">Editar</button>
                    <button type="button" [disabled]="cargando()"
                      (click)="desactivar(proveedor)">Desactivar</button>
                  </td>
                }
              </tr>
            } @empty {
              <tr>
                <td [attr.colspan]="puedeGestionar ? 5 : 4">
                  No hay proveedores activos.
                </td>
              </tr>
            }
          </tbody>
        </table>
      }

      @if (puedeGestionar && formularioVisible()) {
        <form #formulario="ngForm" (ngSubmit)="guardar(formulario)">
          <h3>{{ idEdicion() === null ? 'Crear proveedor' : 'Editar proveedor' }}</h3>
          <label>Nombre
            <input name="nombre" [(ngModel)]="form.nombre"
              required maxlength="150">
          </label>
          <label>Tipo de identificación
            <input name="tipoIdentificacion"
              [(ngModel)]="form.tipoIdentificacion"
              required maxlength="15">
          </label>
          <label>Número de identificación
            <input name="numeroIdentificacion"
              [(ngModel)]="form.numeroIdentificacion"
              required maxlength="20">
          </label>
          <label>Organización ID (opcional)
            <input name="organizacionId" type="number" min="1" step="1"
              [(ngModel)]="form.organizacionId">
          </label>
          <label>Correo (opcional)
            <input name="correo" type="email" email
              [(ngModel)]="form.correo" maxlength="160">
          </label>
          <label>Teléfono (opcional)
            <input name="telefono" [(ngModel)]="form.telefono" maxlength="30">
          </label>
          <label>Dirección (opcional)
            <input name="direccion" [(ngModel)]="form.direccion" maxlength="250">
          </label>
          <button type="submit" [disabled]="cargando()">Guardar</button>
          <button type="button" (click)="cancelar()">Cancelar</button>
        </form>
      }
    </section>
  `
})
export class ProveedoresPageComponent implements OnInit {
  @Input() puedeGestionar = false;
  @Output() sesionVencida = new EventEmitter<void>();

  private readonly api = inject(ProveedoresService);
  protected readonly proveedores = signal<Proveedor[]>([]);
  protected readonly cargando = signal(false);
  protected readonly listaCargada = signal(false);
  protected readonly error = signal('');
  protected readonly formularioVisible = signal(false);
  protected readonly idEdicion = signal<number | null>(null);
  protected form = formularioVacio();

  ngOnInit(): void {
    this.cargar();
  }

  protected cargar(): void {
    this.error.set('');
    this.cargando.set(true);
    this.api.listar().pipe(
      finalize(() => this.cargando.set(false))
    ).subscribe({
      next: datos => {
        this.proveedores.set(datos);
        this.listaCargada.set(true);
      },
      error: problema => this.error.set(this.mensajeError(problema))
    });
  }

  protected nuevo(): void {
    this.idEdicion.set(null);
    this.form = formularioVacio();
    this.formularioVisible.set(true);
  }

  protected editar(proveedor: Proveedor): void {
    this.idEdicion.set(proveedor.proveedorId);
    this.form = {
      organizacionId: proveedor.organizacionId,
      nombre: proveedor.nombre,
      tipoIdentificacion: proveedor.tipoIdentificacion,
      numeroIdentificacion: proveedor.numeroIdentificacion,
      correo: proveedor.correo ?? '',
      telefono: proveedor.telefono ?? '',
      direccion: proveedor.direccion ?? ''
    };
    this.formularioVisible.set(true);
  }

  protected cancelar(): void {
    this.formularioVisible.set(false);
    this.idEdicion.set(null);
    this.form = formularioVacio();
    this.error.set('');
  }

  protected guardar(formulario: NgForm): void {
    if (this.cargando()) return;

    if (
      formulario.invalid ||
      !this.form.nombre.trim() ||
      !this.form.tipoIdentificacion.trim() ||
      !this.form.numeroIdentificacion.trim() ||
      (this.form.organizacionId !== null &&
        (!Number.isInteger(this.form.organizacionId) ||
          this.form.organizacionId < 1))
    ) {
      this.error.set('Revisa los campos obligatorios y los datos ingresados.');
      return;
    }

    const datos: ProveedorDatos = {
      organizacionId: this.form.organizacionId,
      nombre: this.form.nombre.trim(),
      tipoIdentificacion: this.form.tipoIdentificacion.trim(),
      numeroIdentificacion: this.form.numeroIdentificacion.trim(),
      correo: this.form.correo.trim() || null,
      telefono: this.form.telefono.trim() || null,
      direccion: this.form.direccion.trim() || null
    };

    const id = this.idEdicion();
    const peticion = id === null
      ? this.api.crear(datos)
      : this.api.actualizar(id, datos);

    this.error.set('');
    this.cargando.set(true);
    let guardado = false;

    peticion.pipe(
      tap(() => {
        guardado = true;
        this.cancelar();
      }),
      switchMap(() => this.api.listar()),
      finalize(() => this.cargando.set(false))
    ).subscribe({
      next: datos => {
        this.proveedores.set(datos);
        this.listaCargada.set(true);
      },
      error: problema => this.error.set(
        (guardado
          ? 'Se guardó el proveedor, pero no se pudo actualizar la lista. '
          : '') + this.mensajeError(problema)
      )
    });
  }

  protected desactivar(proveedor: Proveedor): void {
    if (this.cargando()) return;
    if (!window.confirm(`¿Desactivar ${proveedor.nombre}?`)) return;

    this.error.set('');
    this.cargando.set(true);
    let desactivado = false;

    this.api.desactivar(proveedor.proveedorId).pipe(
      tap(() => {
        desactivado = true;
      }),
      switchMap(() => this.api.listar()),
      finalize(() => this.cargando.set(false))
    ).subscribe({
      next: datos => {
        this.proveedores.set(datos);
        this.listaCargada.set(true);
      },
      error: problema => this.error.set(
        (desactivado
          ? 'Se desactivó el proveedor, pero no se pudo actualizar la lista. '
          : '') + this.mensajeError(problema)
      )
    });
  }

  private mensajeError(problema: unknown): string {
    if (!(problema instanceof HttpErrorResponse))
      return 'Ocurrió un error inesperado.';
    if (problema.status === 0)
      return 'No se pudo conectar con la API.';
    if (problema.status === 401) {
      this.sesionVencida.emit();
      return 'La sesión venció; vuelve a iniciar sesión.';
    }
    if (problema.status === 403)
      return 'Tu perfil no tiene permiso para esta operación.';
    if (problema.status === 409)
      return problema.error?.mensaje ??
        'El registro entra en conflicto con otro dato.';
    if (problema.status === 400)
      return 'Revisa los campos y sus longitudes.';
    return 'No se pudo completar la operación.';
  }
}
