import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import {
  Component, EventEmitter, Input, OnInit, Output, inject, signal
} from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { Observable, finalize, switchMap, tap } from 'rxjs';
import { AuthService } from '../auth.service';

type Modulo = 'materias' | 'productos' | 'reglas';
type Valor = string | number | boolean | null;
type Registro = Record<string, Valor>;

interface Campo {
  nombre: string;
  etiqueta: string;
  tipo: 'texto' | 'numero';
  obligatorio?: boolean;
  longitud?: number;
  minimo?: number;
  maximo?: number;
  paso?: string;
  inicial?: Valor;
}

interface Catalogo {
  titulo: string;
  url: string;
  id: string;
  campos: Campo[];
}

const catalogos: Record<Modulo, Catalogo> = {
  materias: {
    titulo: 'Materias primas',
    url: '/api/materias-primas',
    id: 'materiaPrimaId',
    campos: [
      { nombre: 'nombre', etiqueta: 'Nombre', tipo: 'texto', obligatorio: true, longitud: 100 },
      { nombre: 'tipo', etiqueta: 'Tipo', tipo: 'texto', obligatorio: true, longitud: 20 },
      { nombre: 'unidad', etiqueta: 'Unidad', tipo: 'texto', obligatorio: true, longitud: 12 },
      { nombre: 'purezaMinimaPct', etiqueta: 'Pureza mínima (%)', tipo: 'numero', obligatorio: true, minimo: 0, maximo: 100, paso: '0.01', inicial: 0 },
      { nombre: 'contaminacionMaximaPct', etiqueta: 'Contaminación máxima (%)', tipo: 'numero', obligatorio: true, minimo: 0, maximo: 100, paso: '0.01', inicial: 100 }
    ]
  },
  productos: {
    titulo: 'Productos',
    url: '/api/productos',
    id: 'productoId',
    campos: [
      { nombre: 'materiaPrimaId', etiqueta: 'ID de materia prima (opcional)', tipo: 'numero', minimo: 1, paso: '1' },
      { nombre: 'codigo', etiqueta: 'Código', tipo: 'texto', obligatorio: true, longitud: 40 },
      { nombre: 'nombre', etiqueta: 'Nombre', tipo: 'texto', obligatorio: true, longitud: 120 },
      { nombre: 'categoria', etiqueta: 'Categoría', tipo: 'texto', obligatorio: true, longitud: 80 },
      { nombre: 'unidad', etiqueta: 'Unidad', tipo: 'texto', obligatorio: true, longitud: 20 },
      { nombre: 'pesoUnitarioKg', etiqueta: 'Peso unitario en kg (opcional)', tipo: 'numero', minimo: -99999999.99, maximo: 99999999.99, paso: '0.01' }
    ]
  },
  reglas: {
    titulo: 'Reglas de clasificación',
    url: '/api/reglas-clasificacion',
    id: 'reglaId',
    campos: [
      { nombre: 'materiaPrimaId', etiqueta: 'ID de materia prima', tipo: 'numero', obligatorio: true, minimo: 1, paso: '1' },
      { nombre: 'nombre', etiqueta: 'Nombre', tipo: 'texto', obligatorio: true, longitud: 100 },
      { nombre: 'purezaMinimaPct', etiqueta: 'Pureza mínima (%)', tipo: 'numero', obligatorio: true, minimo: 0, maximo: 100, paso: '0.01', inicial: 0 },
      { nombre: 'contaminacionMaximaPct', etiqueta: 'Contaminación máxima (%)', tipo: 'numero', obligatorio: true, minimo: 0, maximo: 100, paso: '0.01', inicial: 100 }
    ]
  }
};

@Component({
  selector: 'app-catalogo-page',
  standalone: true,
  imports: [FormsModule],
  template: `
    <section>
      <h2>{{ catalogo.titulo }}</h2>
      @if (modulo === 'reglas') {
        <p>Estas son reglas del catálogo. La clasificación de lotes es una operación diferente y está pendiente.</p>
      }
      <p role="alert">{{ error() }}</p>
      @if (puedeGestionar) {
        <button type="button" [disabled]="cargando()" (click)="nuevo()">Nuevo</button>
      }
      @if (cargando()) { <p>Cargando...</p> }
      @if (listaCargada()) {
        <table>
          <thead>
            <tr>
              <th>ID</th>
              @for (campo of catalogo.campos; track campo.nombre) {
                <th>{{ campo.etiqueta }}</th>
              }
              @if (modulo === 'productos') { <th>Estado</th> }
              @if (puedeGestionar) { <th>Acciones</th> }
            </tr>
          </thead>
          <tbody>
            @for (item of registros(); track item[catalogo.id]) {
              <tr>
                <td>{{ item[catalogo.id] }}</td>
                @for (campo of catalogo.campos; track campo.nombre) {
                  <td>{{ item[campo.nombre] ?? '—' }}</td>
                }
                @if (modulo === 'productos') {
                  <td>{{ item['estado'] }}</td>
                }
                @if (puedeGestionar) {
                  <td>
                    <button type="button" [disabled]="cargando()" (click)="editar(item)">Editar</button>
                    <button type="button" [disabled]="cargando()" (click)="desactivar(item)">Desactivar</button>
                  </td>
                }
              </tr>
            } @empty {
              <tr>
                <td [attr.colspan]="1 + catalogo.campos.length + (puedeGestionar ? 1 : 0) + (modulo === 'productos' ? 1 : 0)">
                  No hay registros activos.
                </td>
              </tr>
            }
          </tbody>
        </table>
      }
      @if (puedeGestionar && formularioVisible()) {
        <form #formulario="ngForm" (ngSubmit)="guardar(formulario)">
          <h3>{{ idEdicion() === null ? 'Nuevo registro' : 'Editar registro' }}</h3>
          @for (campo of catalogo.campos; track campo.nombre) {
            <label>{{ campo.etiqueta }}
              @if (campo.tipo === 'numero') {
                <input type="number" [name]="campo.nombre"
                  [(ngModel)]="datos[campo.nombre]"
                  [required]="!!campo.obligatorio"
                  [attr.min]="campo.minimo ?? null"
                  [attr.max]="campo.maximo ?? null"
                  [attr.step]="campo.paso ?? null">
              } @else {
                <input [name]="campo.nombre"
                  [(ngModel)]="datos[campo.nombre]"
                  [required]="!!campo.obligatorio"
                  [attr.maxlength]="campo.longitud ?? null">
              }
            </label>
          }
          <button type="submit" [disabled]="cargando()">Guardar</button>
          <button type="button" [disabled]="cargando()" (click)="cancelar()">Cancelar</button>
        </form>
      }
    </section>
  `
})
export class CatalogoPageComponent implements OnInit {
  @Input({ required: true }) modulo!: Modulo;
  @Input() puedeGestionar = false;
  @Output() sesionVencida = new EventEmitter<void>();

  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);
  protected catalogo!: Catalogo;
  protected datos: Registro = {};
  protected readonly registros = signal<Registro[]>([]);
  protected readonly error = signal('');
  protected readonly cargando = signal(false);
  protected readonly listaCargada = signal(false);
  protected readonly formularioVisible = signal(false);
  protected readonly idEdicion = signal<number | null>(null);

  ngOnInit(): void {
    this.catalogo = catalogos[this.modulo];
    this.cargar();
  }

  private listar() {
    return this.http.get<Registro[]>(this.catalogo.url, {
      headers: this.auth.cabecerasAutorizacion()
    });
  }

  private cargar(): void {
    this.error.set('');
    this.cargando.set(true);
    this.listar().pipe(
      finalize(() => this.cargando.set(false))
    ).subscribe({
      next: datos => this.mostrarLista(datos),
      error: problema => this.error.set(this.mensajeError(problema))
    });
  }

  protected nuevo(): void {
    this.datos = {};
    for (const campo of this.catalogo.campos) {
      this.datos[campo.nombre] =
        campo.inicial ?? (campo.tipo === 'texto' ? '' : null);
    }
    this.idEdicion.set(null);
    this.formularioVisible.set(true);
    this.error.set('');
  }

  protected editar(item: Registro): void {
    this.datos = {};
    for (const campo of this.catalogo.campos) {
      this.datos[campo.nombre] = item[campo.nombre] ?? null;
    }
    this.idEdicion.set(Number(item[this.catalogo.id]));
    this.formularioVisible.set(true);
    this.error.set('');
  }

  protected cancelar(): void {
    this.formularioVisible.set(false);
    this.idEdicion.set(null);
    this.error.set('');
  }

  protected guardar(formulario: NgForm): void {
    if (this.cargando()) return;

    const datos: Registro = {};
    for (const campo of this.catalogo.campos) {
      const valor = this.datos[campo.nombre];

      if (campo.tipo === 'texto') {
        datos[campo.nombre] =
          typeof valor === 'string' ? valor.trim() : '';

        if (campo.obligatorio && !datos[campo.nombre]) {
          this.error.set('Completa los campos obligatorios.');
          return;
        }
      } else {
        datos[campo.nombre] =
          valor === null || valor === '' ? null : Number(valor);
        const numero = datos[campo.nombre];

        if (
          typeof numero === 'number' &&
          (!Number.isFinite(numero) ||
            (campo.minimo !== undefined && numero < campo.minimo) ||
            (campo.maximo !== undefined && numero > campo.maximo) ||
            (campo.paso === '1' && !Number.isInteger(numero)) ||
            (campo.paso === '0.01' &&
              Math.abs(numero * 100 - Math.round(numero * 100)) > 1e-7)
          )
        ) {
          this.error.set('Revisa los valores numéricos.');
          return;
        }
      }
    }

    if (formulario.invalid) {
      this.error.set('Revisa los campos obligatorios y sus valores.');
      return;
    }

    const id = this.idEdicion();
    const opciones = {
      headers: this.auth.cabecerasAutorizacion()
    };
    const peticion = id === null
      ? this.http.post(this.catalogo.url, datos, opciones)
      : this.http.put(`${this.catalogo.url}/${id}`, datos, opciones);

    this.ejecutar(peticion, 'Se guardó el registro');
  }

  protected desactivar(item: Registro): void {
    if (this.cargando() ||
      !window.confirm('¿Desactivar este registro?')) return;

    const id = Number(item[this.catalogo.id]);
    this.ejecutar(
      this.http.delete(`${this.catalogo.url}/${id}`, {
        headers: this.auth.cabecerasAutorizacion()
      }),
      'Se desactivó el registro'
    );
  }

  private ejecutar(peticion: Observable<unknown>, mensaje: string): void {
    this.error.set('');
    this.cargando.set(true);
    let guardado = false;

    peticion.pipe(
      tap(() => {
        guardado = true;
        this.cancelar();
      }),
      switchMap(() => this.listar()),
      finalize(() => this.cargando.set(false))
    ).subscribe({
      next: datos => this.mostrarLista(datos),
      error: problema => this.error.set(
        (guardado
          ? `${mensaje}, pero no se pudo actualizar la lista. `
          : '') + this.mensajeError(problema)
      )
    });
  }

  private mostrarLista(datos: Registro[]): void {
    this.registros.set(datos);
    this.listaCargada.set(true);
  }

  private mensajeError(problema: unknown): string {
    if (!(problema instanceof HttpErrorResponse)) {
      return 'Ocurrió un error inesperado.';
    }
    if (problema.status === 0) {
      return 'No se pudo conectar con la API.';
    }
    if (problema.status === 401) {
      this.sesionVencida.emit();
      return 'La sesión venció; vuelve a iniciar sesión.';
    }
    if (problema.status === 403) {
      return 'Tu perfil no tiene permiso para esta operación.';
    }
    if (problema.status === 409) {
      return problema.error?.mensaje ??
        'El registro entra en conflicto con otro dato.';
    }
    if (problema.status === 400) {
      return 'Revisa los campos y sus valores.';
    }
    return 'No se pudo completar la operación.';
  }
}
