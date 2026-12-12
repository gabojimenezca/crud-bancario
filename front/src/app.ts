import { DecimalPipe } from '@angular/common';
import { Component, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize, Subscription } from 'rxjs';
import { ExistenciaInput, InventarioApi, mensaje, Producto, ProductoInput, Proveedor, Sesion } from './api';

@Component({
  selector: 'app-root',
  imports: [FormsModule, DecimalPipe],
  templateUrl: './app.html',
})
export class App {
  readonly sesion = inject(Sesion);
  private readonly api = inject(InventarioApi);
  readonly productos = signal<Producto[]>([]);
  readonly proveedores = signal<Proveedor[]>([]);
  readonly cargando = signal(false);
  readonly guardando = signal(false);
  readonly guardandoProveedor = signal(false);
  readonly entrando = signal(false);
  readonly error = signal('');
  readonly formularioUsuario = signal(false);
  readonly creandoUsuario = signal(false);
  readonly errorUsuario = signal('');
  readonly avisoUsuario = signal('');
  usuarioNuevo = '';
  claveNueva = '';
  confirmarClave = '';
  readonly errorEditor = signal('');
  readonly errorProveedor = signal('');
  readonly errorLista = signal('');
  readonly errorCatalogo = signal('');
  readonly aviso = signal('');
  readonly editor = signal<ProductoInput | null>(null);
  readonly objetivo = signal<Producto | null>(null);
  readonly pagina = signal(1);
  readonly haySiguiente = signal(false);
  readonly limite = 12;
  private lista?: Subscription;
  private catalogo?: Subscription;
  private filtro = '';
  editarId: number | null = null;
  nombreUsuario = '';
  password = '';
  busqueda = '';
  nuevoProveedor = '';

  constructor() {
    effect(() => {
      if (this.sesion.actual()) {
        this.cargar(1);
        this.cargarProveedores();
      } else {
        this.lista?.unsubscribe();
        this.catalogo?.unsubscribe();
        this.productos.set([]);
        this.proveedores.set([]);
        this.editor.set(null);
        this.cerrarFormularioUsuario();
        this.objetivo.set(null);
        this.aviso.set('');
        this.errorLista.set('');
        this.errorCatalogo.set('');
        this.busqueda = '';
        this.filtro = '';
      }
    });
  }

  entrar() {
    if (this.entrando()) return;
    this.error.set('');
    this.entrando.set(true);
    this.api.login(this.nombreUsuario.trim(), this.password).pipe(
      finalize(() => { this.password = ''; this.entrando.set(false); }),
    ).subscribe({ error: error => this.error.set(mensaje(error, 'No se pudo iniciar sesión')) });
  }

  abrirFormularioUsuario() {
    this.cerrarFormularioUsuario();
    this.error.set('');
    this.formularioUsuario.set(true);
  }

  cerrarFormularioUsuario() {
    this.formularioUsuario.set(false);
    this.usuarioNuevo = '';
    this.claveNueva = '';
    this.confirmarClave = '';
    this.errorUsuario.set('');
    this.avisoUsuario.set('');
  }

  crearUsuario() {
    if (this.creandoUsuario()) return;
    this.errorUsuario.set('');
    this.avisoUsuario.set('');
    const nombre = this.usuarioNuevo.trim();
    if (!nombre || this.claveNueva.length < 12) {
      this.errorUsuario.set('Escribe un nombre y una contraseña de al menos 12 caracteres.');
      return;
    }
    if (this.claveNueva !== this.confirmarClave) {
      this.errorUsuario.set('Las contraseñas deben coincidir.');
      return;
    }
    this.creandoUsuario.set(true);
    this.api.crearUsuario(nombre, this.claveNueva)
      .pipe(finalize(() => this.creandoUsuario.set(false)))
      .subscribe({
        next: usuario => {
          this.cerrarFormularioUsuario();
          this.nombreUsuario = usuario.nombreUsuario;
          this.avisoUsuario.set('Cuenta creada. Ya puedes iniciar sesión.');
        },
        error: error => {
          if (this.formularioUsuario()) {
            this.errorUsuario.set(mensaje(error, 'No se pudo crear el usuario'));
          }
        },
      });
  }

  buscar() {
    this.filtro = this.busqueda.trim();
    this.cargar(1);
  }

  cargar(pagina: number) {
    this.lista?.unsubscribe();
    this.errorLista.set('');
    this.cargando.set(true);
    const token = this.sesion.actual()?.token;
    this.lista = this.api.productos(this.filtro, pagina, this.limite)
      .pipe(finalize(() => this.cargando.set(false)))
      .subscribe({
        next: productos => {
          if (this.sesion.actual()?.token !== token) return;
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

  cargarProveedores() {
    this.catalogo?.unsubscribe();
    this.errorCatalogo.set('');
    this.catalogo = this.api.proveedores().subscribe({
      next: proveedores => this.proveedores.set(proveedores),
      error: error => this.errorCatalogo.set(mensaje(error, 'No se pudieron cargar los proveedores')),
    });
  }

  abrirEditor(producto?: Producto) {
    this.editarId = producto?.productoId ?? null;
    this.errorEditor.set('');
    this.errorProveedor.set('');
    this.aviso.set('');
    this.nuevoProveedor = '';
    this.editor.set({
      nombre: producto?.nombre ?? '',
      descripcion: producto?.descripcion ?? '',
      existencias: producto?.existencias.map(({ proveedorId, numeroLote, precio, stock }) =>
        ({ proveedorId, numeroLote, precio, stock })) ?? [],
    });
  }

  agregarExistencia(producto: ProductoInput) {
    producto.existencias.push({ proveedorId: null, numeroLote: null, precio: null, stock: null });
  }

  guardar(producto: ProductoInput) {
    if (this.guardando() || this.guardandoProveedor()) return;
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
    const token = this.sesion.actual()?.token;
    const id = this.editarId;
    this.guardando.set(true);
    this.api.guardar({ nombre, descripcion: producto.descripcion?.trim() || null, existencias }, id)
      .pipe(finalize(() => this.guardando.set(false)))
      .subscribe({
        next: () => {
          if (this.sesion.actual()?.token !== token) return;
          this.editor.set(null);
          this.aviso.set(id === null ? 'Producto creado.' : 'Producto actualizado.');
          this.cargar(id === null ? 1 : this.pagina());
        },
        error: error => this.errorEditor.set(mensaje(error, 'No se pudo guardar el producto')),
      });
  }

  crearProveedor() {
    const nombre = this.nuevoProveedor.trim();
    if (!nombre || nombre.length > 150 || this.guardandoProveedor()) return;
    const token = this.sesion.actual()?.token;
    this.errorProveedor.set('');
    this.guardandoProveedor.set(true);
    this.api.crearProveedor(nombre).pipe(finalize(() => this.guardandoProveedor.set(false))).subscribe({
      next: () => {
        if (this.sesion.actual()?.token !== token) return;
        this.nuevoProveedor = '';
        this.cargarProveedores();
      },
      error: error => this.errorProveedor.set(mensaje(error, 'No se pudo crear el proveedor')),
    });
  }

  confirmarEliminacion(producto: Producto) {
    if (this.guardando()) return;
    const token = this.sesion.actual()?.token;
    this.errorEditor.set('');
    this.aviso.set('');
    this.guardando.set(true);
    this.api.eliminar(producto.productoId).pipe(finalize(() => this.guardando.set(false))).subscribe({
      next: () => {
        if (this.sesion.actual()?.token !== token) return;
        this.objetivo.set(null);
        this.aviso.set('Producto eliminado.');
        this.cargar(this.pagina());
      },
      error: error => this.errorEditor.set(mensaje(error, 'No se pudo eliminar el producto')),
    });
  }
}
