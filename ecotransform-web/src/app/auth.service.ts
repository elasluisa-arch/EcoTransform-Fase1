import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable, catchError, throwError } from 'rxjs';

export interface Usuario {
  id: number;
  nombreCompleto: string;
  correo: string;
  codigoPerfil: string;
  organizacion: string | null;
  activo: boolean;
}

export interface RespuestaLogin {
  accessToken: string;
  expiraUtc: string;
  usuario: Usuario;
}

export const REQUISITOS_CLAVE =
  'La contraseña debe tener entre 8 y 128 caracteres, con mayúscula, minúscula, número y símbolo.';

export const PATRON_CLAVE =
  '(?=.*[a-z])(?=.*[A-Z])(?=.*\\d)(?=.*[^A-Za-z0-9\\s]).{8,128}';

export function claveSegura(clave: string): boolean {
  return new RegExp(`^${PATRON_CLAVE}$`).test(clave);
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private token: string | null = null;

  iniciarSesion(correo: string, clave: string): Observable<RespuestaLogin> {
    return this.http.post<RespuestaLogin>('/api/auth/login', {
      correo,
      clave
    });
  }

  solicitarRecuperacion(correo: string): Observable<unknown> {
    return this.http.post('/api/auth/olvide-clave', { correo });
  }

  restablecerClave(token: string, claveNueva: string): Observable<unknown> {
    return this.http.post('/api/auth/restablecer-clave', { token, claveNueva });
  }

  obtenerPerfil(token: string): Observable<Usuario> {
    this.token = token;
    return this.http.get<Usuario>('/api/auth/me', {
      headers: this.cabecerasAutorizacion()
    }).pipe(
      catchError(error => {
        this.cerrarSesion();
        return throwError(() => error);
      })
    );
  }

  cabecerasAutorizacion(): HttpHeaders {
    return this.token
      ? new HttpHeaders({ Authorization: `Bearer ${this.token}` })
      : new HttpHeaders();
  }

  cerrarSesion(): void {
    this.token = null;
  }
}
