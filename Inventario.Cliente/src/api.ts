import { HttpClient, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject, Injectable, InjectionToken, signal } from '@angular/core';
import { catchError, tap, throwError } from 'rxjs';

export interface Proveedor { proveedorId: number; nombre: string; }
export interface ExistenciaInput {
  proveedorId: number | null;
  numeroLote: string | null;
  precio: number | null;
  stock: number | null;
}
export interface Existencia extends ExistenciaInput {
  inventarioId: number;
  proveedor: string | null;
  precio: number;
  stock: number;
}
export interface ProductoInput {
  nombre: string;
  descripcion: string | null;
  existencias: ExistenciaInput[];
}
export interface Producto extends ProductoInput {
  productoId: number;
  existencias: Existencia[];
}
interface Login { accessToken: string; expiresIn: number; }

export const API_URL = new InjectionToken<string>('API_URL');
const STORAGE = 'inventario.sesion';

@Injectable({ providedIn: 'root' })
export class Sesion {
  private readonly estado = signal(this.leer());
  readonly actual = this.estado.asReadonly();
  private reloj?: ReturnType<typeof setTimeout>;

  constructor() {
    const sesion = this.actual();
    if (sesion) this.programar(sesion.vence);
  }

  iniciar(login: Login) {
    const sesion = { token: login.accessToken, vence: Date.now() + login.expiresIn * 1000 };
    sessionStorage.setItem(STORAGE, JSON.stringify(sesion));
    this.estado.set(sesion);
    this.programar(sesion.vence);
  }

  cerrar() {
    clearTimeout(this.reloj);
    sessionStorage.removeItem(STORAGE);
    this.estado.set(null);
  }

  private programar(vence: number) {
    clearTimeout(this.reloj);
    this.reloj = setTimeout(() => this.cerrar(), Math.max(0, vence - Date.now()));
  }

  private leer(): { token: string; vence: number } | null {
    try {
      const sesion = JSON.parse(sessionStorage.getItem(STORAGE) ?? 'null');
      if (typeof sesion?.token === 'string' && sesion.vence > Date.now()) return sesion;
    } catch {}
    sessionStorage.removeItem(STORAGE);
    return null;
  }
}

export const autenticar: HttpInterceptorFn = (request, next) => {
  const url = inject(API_URL);
  const sesion = inject(Sesion);
  const token = sesion.actual()?.token;
  if (!token || !request.url.startsWith(url + '/') || request.url === url + '/auth/login') {
    return next(request);
  }
  return next(request.clone({ setHeaders: { Authorization: 'Bearer ' + token } })).pipe(
    catchError(error => {
      if (error instanceof HttpErrorResponse && error.status === 401 && sesion.actual()?.token === token) {
        sesion.cerrar();
      }
      return throwError(() => error);
    }),
  );
};

@Injectable({ providedIn: 'root' })
export class InventarioApi {
  private readonly http = inject(HttpClient);
  private readonly url = inject(API_URL);
  private readonly sesion = inject(Sesion);

  login(nombreUsuario: string, password: string) {
    return this.http.post<Login>(this.url + '/auth/login', { nombreUsuario, password })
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
  guardar(producto: ProductoInput, id: number | null) {
    return id === null
      ? this.http.post<Producto>(this.url + '/productos', producto)
      : this.http.put<Producto>(this.url + '/productos/' + id, producto);
  }
  eliminar(id: number) {
    return this.http.delete<void>(this.url + '/productos/' + id);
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
