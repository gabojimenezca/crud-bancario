import { DecimalPipe } from '@angular/common';
import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { finalize, Subscription } from 'rxjs';
import type { Producto } from '../models/inventario.models';
import { InventarioApi, mensaje } from '../services/inventario-api.service';
import { FormularioProductoComponent } from './formulario-producto.component';

@Component({
  selector: 'app-lista-productos',
  imports: [FormsModule, DecimalPipe, FormularioProductoComponent],
  templateUrl: '../views/lista-productos.html',
})
export class ListaProductosComponent implements OnInit {
  private readonly api = inject(InventarioApi);
  private readonly destroyRef = inject(DestroyRef);
  private lista?: Subscription;
  private filtro = '';
  private readonly limite = 12;
  readonly productos = signal<Producto[]>([]);
  readonly cargando = signal(false);
  readonly guardando = signal(false);
  readonly errorEditor = signal('');
  readonly errorLista = signal('');
  readonly aviso = signal('');
  readonly editor = signal<{ producto: Producto | null } | null>(null);
  readonly objetivo = signal<Producto | null>(null);
  readonly pagina = signal(1);
  readonly haySiguiente = signal(false);
  busqueda = '';

  ngOnInit() {
    this.cargar(1);
  }

  buscar() {
    this.filtro = this.busqueda.trim();
    this.cargar(1);
  }

  cargar(pagina: number) {
    this.lista?.unsubscribe();
    this.errorLista.set('');
    this.cargando.set(true);
    this.lista = this.api.productos(this.filtro, pagina, this.limite)
      .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.cargando.set(false)))
      .subscribe({
        next: productos => {
          if (pagina > 1 && productos.length === 0) {
            this.cargar(pagina - 1);
            return;
          }
          this.productos.set(productos);
          this.pagina.set(pagina);
          this.haySiguiente.set(productos.length === this.limite);
        },
        error: error => this.errorLista.set(mensaje(error, 'No se pudieron cargar los productos')),
      });
  }

  abrirEditor(producto: Producto | null = null) {
    this.aviso.set('');
    this.editor.set({ producto });
  }

  productoGuardado(nuevo: boolean) {
    this.editor.set(null);
    this.aviso.set(nuevo ? 'Producto creado.' : 'Producto actualizado.');
    this.cargar(nuevo ? 1 : this.pagina());
  }

  confirmarEliminacion(producto: Producto) {
    if (this.guardando()) return;
    this.errorEditor.set('');
    this.aviso.set('');
    this.guardando.set(true);
    this.api.eliminar(producto.productoId).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.guardando.set(false)),
    ).subscribe({
      next: () => {
        this.objetivo.set(null);
        this.aviso.set('Producto eliminado.');
        this.cargar(this.pagina());
      },
      error: error => this.errorEditor.set(mensaje(error, 'No se pudo eliminar el producto')),
    });
  }
}
