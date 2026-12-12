import { Component, inject, signal } from '@angular/core';
import { Sesion } from '../services/sesion.service';
import { InicioSesionComponent } from './inicio-sesion.component';
import { RegistroUsuarioComponent } from './registro-usuario.component';
import { ListaProductosComponent } from './lista-productos.component';

@Component({
  selector: 'app-root',
  imports: [InicioSesionComponent, RegistroUsuarioComponent, ListaProductosComponent],
  templateUrl: '../views/app.html',
})
export class App {
  readonly sesion = inject(Sesion);
  readonly registroAbierto = signal(false);
  readonly nombreUsuario = signal('');
  readonly avisoRegistro = signal('');

  abrirRegistro() {
    this.avisoRegistro.set('');
    this.registroAbierto.set(true);
  }

  usuarioCreado(nombre: string) {
    this.nombreUsuario.set(nombre);
    this.avisoRegistro.set('Cuenta creada. Ya puedes iniciar sesión.');
    this.registroAbierto.set(false);
  }

  cerrarSesion() {
    this.avisoRegistro.set('');
    this.sesion.cerrar();
  }
}
