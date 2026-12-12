import { Injectable, signal } from '@angular/core';
import type { LoginResponse } from '../models/inventario.models';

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

  iniciar(login: LoginResponse) {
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
