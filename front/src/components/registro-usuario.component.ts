import { Component, DestroyRef, inject, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { InventarioApi, mensaje } from '../services/inventario-api.service';

@Component({
  selector: 'app-registro-usuario',
  imports: [FormsModule],
  templateUrl: '../views/registro-usuario.html',
})
export class RegistroUsuarioComponent {
  private readonly api = inject(InventarioApi);
  private readonly destroyRef = inject(DestroyRef);
  readonly cerrarFormularioUsuario = output<void>();
  readonly usuarioCreado = output<string>();
  readonly creandoUsuario = signal(false);
  readonly errorUsuario = signal('');
  usuarioNuevo = '';
  claveNueva = '';
  confirmarClave = '';

  crearUsuario() {
    if (this.creandoUsuario()) return;
    this.errorUsuario.set('');
    const nombre = this.usuarioNuevo.trim();
    if (!nombre) {
      this.errorUsuario.set('Escribe un nombre de usuario.');
      return;
    }
    if (this.claveNueva !== this.confirmarClave) {
      this.errorUsuario.set('Las contraseñas deben coincidir.');
      return;
    }
    this.creandoUsuario.set(true);
    this.api.crearUsuario(nombre, this.claveNueva).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.creandoUsuario.set(false)),
    ).subscribe({
      next: usuario => this.usuarioCreado.emit(usuario.nombreUsuario),
      error: error => this.errorUsuario.set(mensaje(error, 'No se pudo crear el usuario')),
    });
  }
}
