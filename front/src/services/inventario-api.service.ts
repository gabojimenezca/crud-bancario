import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable, InjectionToken } from '@angular/core';
import { tap } from 'rxjs';
import type { LimitesStock, LoginResponse, Producto, ProductoInput, Proveedor } from '../models/inventario.models';
import { Sesion } from './sesion.service';

export const API_URL = new InjectionToken<string>('API_URL');

@Injectable({ providedIn: 'root' })
export class InventarioApi {
  private readonly http = inject(HttpClient);
  private readonly url = inject(API_URL);
  private readonly sesion = inject(Sesion);

  login(nombreUsuario: string, password: string) {
    return this.http.post<LoginResponse>(this.url + '/auth/login', { nombreUsuario, password })
      .pipe(tap(login => this.sesion.iniciar(login)));
  }
  crearUsuario(nombreUsuario: string, password: string) {
    return this.http.post<{ usuarioId: number; nombreUsuario: string }>(
      this.url + '/usuarios', { nombreUsuario, password },
    );
  }
  productos(buscar: string, pagina: number, limite: number) {
    return this.http.get<Producto[]>(this.url + '/productos', { params: { buscar, pagina, limite } });
  }
  guardar(producto: ProductoInput, id: number | null, clave: string | null) {
    return id === null
      ? this.http.post<Producto>(this.url + '/productos', producto, {
          headers: clave ? { 'Idempotency-Key': clave } : undefined,
        })
      : this.http.put<Producto>(this.url + '/productos/' + id, producto);
  }
  eliminar(id: number) {
    return this.http.delete<void>(this.url + '/productos/' + id);
  }
  limitesStock() {
    return this.http.get<LimitesStock>(this.url + '/productos/limites-stock');
  }

  proveedores() {
    return this.http.get<Proveedor[]>(this.url + '/proveedores');
  }
  crearProveedor(nombre: string) {
    return this.http.post<Proveedor>(this.url + '/proveedores', { nombre });
  }
}

export function mensaje(error: unknown, accion: string) {
  if (error instanceof HttpErrorResponse) {
    console.warn(accion, { status: error.status, traceId: error.error?.traceId });
    if (error.status === 0) return 'No se pudo conectar con la API. Comprueba que esté en ejecución.';
    if (error.status === 400 && error.error?.errors) return 'Revisa los campos del formulario e intenta de nuevo.';
    if (error.status < 500 && typeof error.error?.title === 'string') return error.error.title;
  } else {
    console.error(accion, error);
  }
  return accion + '. Intenta de nuevo.';
}
