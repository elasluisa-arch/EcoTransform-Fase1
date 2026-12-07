import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AuthService } from './auth.service';

export interface Proveedor {
  proveedorId: number;
  organizacionId: number | null;
  nombre: string;
  tipoIdentificacion: string;
  numeroIdentificacion: string;
  correo: string | null;
  telefono: string | null;
  direccion: string | null;
  activo: boolean;
}

export interface ProveedorDatos {
  organizacionId: number | null;
  nombre: string;
  tipoIdentificacion: string;
  numeroIdentificacion: string;
  correo: string | null;
  telefono: string | null;
  direccion: string | null;
}

@Injectable({ providedIn: 'root' })
export class ProveedoresService {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);
  private readonly url = '/api/proveedores';

  listar(): Observable<Proveedor[]> {
    return this.http.get<Proveedor[]>(this.url, {
      headers: this.auth.cabecerasAutorizacion()
    });
  }

  buscar(id: number): Observable<Proveedor> {
    return this.http.get<Proveedor>(`${this.url}/${id}`, {
      headers: this.auth.cabecerasAutorizacion()
    });
  }

  crear(datos: ProveedorDatos): Observable<Proveedor> {
    return this.http.post<Proveedor>(this.url, datos, {
      headers: this.auth.cabecerasAutorizacion()
    });
  }

  actualizar(id: number, datos: ProveedorDatos): Observable<Proveedor> {
    return this.http.put<Proveedor>(`${this.url}/${id}`, datos, {
      headers: this.auth.cabecerasAutorizacion()
    });
  }

  desactivar(id: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`, {
      headers: this.auth.cabecerasAutorizacion()
    });
  }
}
