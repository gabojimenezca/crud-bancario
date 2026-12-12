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
export interface LoginResponse { accessToken: string; expiresIn: number; }

export interface LimitesStock { minimo: number; maximo: number; }
