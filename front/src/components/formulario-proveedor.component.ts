import { Component, DestroyRef, inject, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { InventarioApi, mensaje } from '../services/inventario-api.service';

@Component({
  selector: 'app-formulario-proveedor',
  imports: [FormsModule],
  templateUrl: '../views/formulario-proveedor.html',
})
export class FormularioProveedorComponent {
  private readonly api = inject(InventarioApi);
  private readonly destroyRef = inject(DestroyRef);
  readonly guardando = signal(false);
  readonly errorProveedor = signal('');
  readonly cambioGuardando = output<boolean>();
  readonly proveedorCreado = output<void>();
  nuevoProveedor = '';

  crearProveedor() {
    const nombre = this.nuevoProveedor.trim();
    if (!nombre || this.guardando()) return;
    this.errorProveedor.set('');
    this.guardando.set(true);
    this.cambioGuardando.emit(true);
    this.api.crearProveedor(nombre).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => {
        this.guardando.set(false);
        if (!this.destroyRef.destroyed) this.cambioGuardando.emit(false);
      }),
    ).subscribe({
      next: () => {
        this.nuevoProveedor = '';
        this.proveedorCreado.emit();
      },
      error: error => this.errorProveedor.set(mensaje(error, 'No se pudo crear el proveedor')),
    });
  }
}
