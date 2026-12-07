import { HttpErrorResponse } from '@angular/common/http';
import {
  Component, EventEmitter, Input, OnInit, Output, inject, signal
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize, forkJoin } from 'rxjs';
import {
  ClasificacionLote, ClasificacionService, Lote, ReglaClasificacion
} from '../clasificacion.service';

@Component({
  selector: 'app-clasificacion-page',
  standalone: true,
  imports: [FormsModule],
  template: `
    <section>
      <h2>Clasificación de lotes</h2>
      <p role="alert">{{ error() }}</p>
      @if (mensaje()) {
        <p role="status">{{ mensaje() }}</p>
      }

      @if (cargando() && lotes().length === 0) {
        <p>Cargando...</p>
      }

      <table>
        <thead>
          <tr>
            <th>Lote</th><th>Materia prima</th><th>Peso (kg)</th>
            <th>Pureza</th><th>Contaminación</th><th>Estado</th><th>Acciones</th>
          </tr>
        </thead>
        <tbody>
          @for (lote of lotes(); track lote.loteId) {
            <tr>
              <td>{{ lote.codigoLote }}</td>
              <td>{{ lote.materiaPrima }}</td>
              <td>{{ lote.pesoInicialKg }}</td>
              <td>{{ formatoPct(lote.purezaObservadaPct) }}</td>
              <td>{{ formatoPct(lote.contaminacionObservadaPct) }}</td>
              <td>{{ lote.estadoClasificacion }}</td>
              <td>
                @if (puedeClasificar) {
                  <button type="button" [disabled]="cargando()"
                    (click)="abrirClasificar(lote)">Clasificar</button>
                }
                <button type="button" [disabled]="cargando()"
                  (click)="verHistorial(lote)">Historial</button>
              </td>
            </tr>
          } @empty {
            @if (!cargando()) {
              <tr><td colspan="7">No hay lotes registrados.</td></tr>
            }
          }
        </tbody>
      </table>

      @if (puedeClasificar && loteSeleccionado(); as lote) {
        <form (ngSubmit)="clasificar(lote)">
          <h3>Clasificar {{ lote.codigoLote }}</h3>
          <label>Regla
            <select name="reglaId" [(ngModel)]="reglaId" required>
              <option [ngValue]="null" disabled>Selecciona una regla</option>
              @for (regla of reglasDe(lote); track regla.reglaId) {
                <option [ngValue]="regla.reglaId">
                  {{ regla.nombre }} (pureza ≥ {{ regla.purezaMinimaPct }}%,
                  contaminación ≤ {{ regla.contaminacionMaximaPct }}%)
                </option>
              }
            </select>
          </label>
          @if (reglasDe(lote).length === 0) {
            <p>No hay reglas activas para {{ lote.materiaPrima }}.</p>
          }
          <button type="submit" [disabled]="cargando() || reglaId === null">
            Aplicar clasificación
          </button>
          <button type="button" (click)="cerrarFormulario()">Cancelar</button>
        </form>
      }

      @if (historialLote(); as lote) {
        <h3>Historial de {{ lote.codigoLote }}</h3>
        <table>
          <thead>
            <tr><th>Fecha (UTC)</th><th>Decisión</th><th>Regla</th><th>Usuario</th><th>Motivo</th></tr>
          </thead>
          <tbody>
            @for (item of historial(); track item.clasificacionId) {
              <tr>
                <td>{{ item.fechaClasificacionUtc }}</td>
                <td>{{ item.decision }}</td>
                <td>{{ item.regla ?? '—' }}</td>
                <td>{{ item.usuario }}</td>
                <td>{{ item.motivo ?? '—' }}</td>
              </tr>
            } @empty {
              <tr><td colspan="5">Este lote aún no tiene clasificaciones.</td></tr>
            }
          </tbody>
        </table>
      }
    </section>
  `
})
export class ClasificacionPageComponent implements OnInit {
  @Input() puedeClasificar = false;
  @Output() sesionVencida = new EventEmitter<void>();

  private readonly api = inject(ClasificacionService);

  protected readonly lotes = signal<Lote[]>([]);
  protected readonly reglas = signal<ReglaClasificacion[]>([]);
  protected readonly historial = signal<ClasificacionLote[]>([]);
  protected readonly historialLote = signal<Lote | null>(null);
  protected readonly loteSeleccionado = signal<Lote | null>(null);
  protected readonly cargando = signal(false);
  protected readonly error = signal('');
  protected readonly mensaje = signal('');
  protected reglaId: number | null = null;

  ngOnInit(): void {
    this.cargar();
  }

  protected formatoPct(valor: number | null): string {
    return valor === null ? '—' : `${valor}%`;
  }

  protected reglasDe(lote: Lote): ReglaClasificacion[] {
    return this.reglas().filter(r => r.materiaPrimaId === lote.materiaPrimaId);
  }

  private cargar(): void {
    this.error.set('');
    this.cargando.set(true);

    forkJoin({
      lotes: this.api.listarLotes(),
      reglas: this.api.listarReglas()
    }).pipe(
      finalize(() => this.cargando.set(false))
    ).subscribe({
      next: ({ lotes, reglas }) => {
        this.lotes.set(lotes);
        this.reglas.set(reglas);
      },
      error: problema => this.mostrarError(problema)
    });
  }

  protected abrirClasificar(lote: Lote): void {
    this.loteSeleccionado.set(lote);
    this.historialLote.set(null);
    this.reglaId = null;
    this.error.set('');
    this.mensaje.set('');
  }

  protected cerrarFormulario(): void {
    this.loteSeleccionado.set(null);
    this.reglaId = null;
  }

  protected clasificar(lote: Lote): void {
    if (this.cargando() || this.reglaId === null) return;

    this.error.set('');
    this.mensaje.set('');
    this.cargando.set(true);

    this.api.clasificar(lote.loteId, this.reglaId).pipe(
      finalize(() => this.cargando.set(false))
    ).subscribe({
      next: resultado => {
        this.mensaje.set(`${resultado.decision}: ${resultado.motivo ?? ''}`);
        this.cerrarFormulario();
        this.cargar();
      },
      error: problema => this.mostrarError(problema)
    });
  }

  protected verHistorial(lote: Lote): void {
    this.error.set('');
    this.mensaje.set('');
    this.loteSeleccionado.set(null);
    this.cargando.set(true);

    this.api.historial(lote.loteId).pipe(
      finalize(() => this.cargando.set(false))
    ).subscribe({
      next: datos => {
        this.historial.set(datos);
        this.historialLote.set(lote);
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
      this.error.set('Tu perfil no tiene permiso para esta operación.');
    } else if (problema.status === 0) {
      this.error.set('No se pudo conectar con la API.');
    } else {
      this.error.set(problema.error?.mensaje ?? 'No se pudo completar la operación.');
    }
  }
}
