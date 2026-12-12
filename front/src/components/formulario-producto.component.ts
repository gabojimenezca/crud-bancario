import { Component, DestroyRef, inject, input, OnInit, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { finalize, Subscription } from 'rxjs';
import type { LimitesStock, Producto, ProductoInput, Proveedor } from '../models/inventario.models';
import { InventarioApi, mensaje } from '../services/inventario-api.service';
import { FormularioProveedorComponent } from './formulario-proveedor.component';

@Component({
  selector: 'app-formulario-producto',
  imports: [FormsModule, FormularioProveedorComponent],
  templateUrl: '../views/formulario-producto.html',
})
export class FormularioProductoComponent implements OnInit {
  private readonly api = inject(InventarioApi);
  private readonly destroyRef = inject(DestroyRef);
  private catalogo?: Subscription;
  private ingreso?: { cuerpo: string; clave: string };
  readonly producto = input<Producto | null>(null);
  readonly cancelar = output<void>();
  readonly guardado = output<boolean>();
  readonly proveedores = signal<Proveedor[]>([]);
  readonly guardando = signal(false);
  readonly guardandoProveedor = signal(false);
  readonly errorEditor = signal('');
  readonly errorCatalogo = signal('');
  readonly limitesStock = signal<LimitesStock | null>(null);
  articulo: ProductoInput = { nombre: '', descripcion: null, existencias: [] };

  ngOnInit() {
    const producto = this.producto();
    if (producto) {
      this.articulo = {
        nombre: producto.nombre,
        descripcion: producto.descripcion,
        existencias: producto.existencias.map(({ proveedorId, numeroLote, precio, stock }) =>
          ({ proveedorId, numeroLote, precio, stock })),
      };
    }
    this.cargarProveedores();
    this.api.limitesStock().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: limites => this.limitesStock.set(limites),
      error: error => mensaje(error, 'No se pudieron cargar los límites de stock'),
    });
  }

  cargarProveedores() {
    this.catalogo?.unsubscribe();
    this.errorCatalogo.set('');
    this.catalogo = this.api.proveedores().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: proveedores => this.proveedores.set(proveedores),
      error: error => this.errorCatalogo.set(mensaje(error, 'No se pudieron cargar los proveedores')),
    });
  }

  agregarExistencia(articulo: ProductoInput) {
    articulo.existencias.push({ proveedorId: null, numeroLote: null, precio: null, stock: null });
  }

  errorStock(stock: number | null) {
    if (stock === null) return 'Escribe una cantidad de stock.';
    if (!Number.isInteger(stock)) return 'El stock debe ser un número entero.';
    if (stock < 0) return 'El stock no puede ser negativo.';
    const limites = this.limitesStock();
    if (limites && (stock > limites.valor)) {
      return 'El stock debe estar entre 0 y ' + limites.valor + '.';
    }
    return '';
  }

  stockInvalido() {
    return this.articulo.existencias.some(fila => !!this.errorStock(fila.stock));
  }

  guardar(producto: ProductoInput) {
    if (this.guardando() || this.guardandoProveedor() || this.stockInvalido()) return;
    this.errorEditor.set('');
    const nombre = producto.nombre.trim();
    if (!nombre) {
      this.errorEditor.set('Escribe el nombre del producto.');
      return;
    }
    const existencias = producto.existencias.map(e => ({ ...e, numeroLote: e.numeroLote?.trim() || null }));
    if (existencias.some(e => e.proveedorId === null && !e.numeroLote)) {
      this.errorEditor.set('Cada existencia necesita un proveedor o un lote.');
      return;
    }
    const id = this.producto()?.productoId ?? null;
    const solicitud = { nombre, descripcion: producto.descripcion?.trim() || null, existencias };
    let clave: string | null = null;
    if (id === null) {
      const cuerpo = JSON.stringify(solicitud);
      if (this.ingreso?.cuerpo !== cuerpo) {
        this.ingreso = { cuerpo, clave: crypto.randomUUID() };
      }
      clave = this.ingreso.clave;
    }
    this.guardando.set(true);
    this.api.guardar(solicitud, id, clave)
      .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.guardando.set(false)))
      .subscribe({
        next: () => {
          this.ingreso = undefined;
          this.guardado.emit(id === null);
        },
        error: error => this.errorEditor.set(mensaje(error, 'No se pudo guardar el producto')),
      });
  }
}
