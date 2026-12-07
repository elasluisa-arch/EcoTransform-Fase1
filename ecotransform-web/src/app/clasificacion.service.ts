import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AuthService } from './auth.service';

export interface Lote {
  loteId: number;
  recepcionId: number;
  materiaPrimaId: number;
  materiaPrima: string;
  codigoLote: string;
  pesoInicialKg: number;
  purezaObservadaPct: number | null;
  contaminacionObservadaPct: number | null;
  estadoClasificacion: string;
  fechaRegistroUtc: string;
}

export interface ClasificacionLote {
  clasificacionId: number;
  loteId: number;
  reglaId: number | null;
  regla: string | null;
  usuarioId: number;
  usuario: string;
  decision: string;
  motivo: string | null;
  fechaClasificacionUtc: string;
}

export interface ReglaClasificacion {
  reglaId: number;
  materiaPrimaId: number;
  nombre: string;
  purezaMinimaPct: number;
  contaminacionMaximaPct: number;
  activa: boolean;
}

@Injectable({ providedIn: 'root' })
export class ClasificacionService {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);

  listarLotes(): Observable<Lote[]> {
    return this.http.get<Lote[]>('/api/lotes', { headers: this.auth.cabecerasAutorizacion() });
  }

  listarReglas(): Observable<ReglaClasificacion[]> {
    return this.http.get<ReglaClasificacion[]>('/api/reglas-clasificacion', {
      headers: this.auth.cabecerasAutorizacion()
    });
  }

  historial(loteId: number): Observable<ClasificacionLote[]> {
    return this.http.get<ClasificacionLote[]>(`/api/lotes/${loteId}/clasificaciones`, {
      headers: this.auth.cabecerasAutorizacion()
    });
  }

  clasificar(loteId: number, reglaId: number): Observable<ClasificacionLote> {
    return this.http.post<ClasificacionLote>(
      `/api/lotes/${loteId}/clasificar`,
      { reglaId },
      { headers: this.auth.cabecerasAutorizacion() });
  }
}
