import { Component, DestroyRef, inject, input, model, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { InventarioApi, mensaje } from '../services/inventario-api.service';

@Component({
  selector: 'app-inicio-sesion',
  imports: [FormsModule],
  templateUrl: '../views/inicio-sesion.html',
})
export class InicioSesionComponent {
  private readonly api = inject(InventarioApi);
  private readonly destroyRef = inject(DestroyRef);
  readonly nombreUsuario = model('');
  readonly avisoUsuario = input('');
  readonly abrirFormularioUsuario = output<void>();
  readonly entrando = signal(false);
  readonly error = signal('');
  password = '';

  entrar() {
    if (this.entrando()) return;
    this.error.set('');
    this.entrando.set(true);
    this.api.login(this.nombreUsuario().trim(), this.password).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => { this.password = ''; this.entrando.set(false); }),
    ).subscribe({ error: error => this.error.set(mensaje(error, 'No se pudo iniciar sesión')) });
  }
}
