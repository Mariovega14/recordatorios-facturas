export const ESTADOS = ['activo', 'primerrecordatorio', 'segundorecordatorio', 'desactivado'] as const;

export type EstadoFactura = (typeof ESTADOS)[number];

export const ETIQUETAS_ESTADO: Record<EstadoFactura, string> = {
  activo: 'Activo',
  primerrecordatorio: 'Primer recordatorio',
  segundorecordatorio: 'Segundo recordatorio',
  desactivado: 'Desactivado',
};

/** Estados que reciben recordatorio. */
export const ESTADOS_PENDIENTES: readonly EstadoFactura[] = ['primerrecordatorio', 'segundorecordatorio'];

export const estaPendiente = (estado: EstadoFactura) => ESTADOS_PENDIENTES.includes(estado);

export interface Cliente {
  id: string;
  nombre: string;
  email: string;
}

export interface Factura {
  id: string;
  clienteId: string;
  clienteNombre: string;
  numero: string;
  valor: number;
  fechaEmision: string;
  fechaVencimiento: string;
  // 0 = vence hoy, negativo = vencida.
  diasParaVencer: number;
  estado: EstadoFactura;
  // Si muestra el botón de enviar recordatorio.
  puedeAvanzar: boolean;
}

/** Respuesta de POST /api/clientes/{id}/facturas. */
export interface FacturaCreada {
  id: string;
  clienteId: string;
  numero: string;
  valor: number;
  fechaEmision: string;
  fechaVencimiento: string;
  estado: EstadoFactura;
}

export interface ResultadoFactura {
  facturaId: string;
  numero: string;
  estadoAnterior: EstadoFactura;
  estadoNuevo: EstadoFactura;
  correoEnviado: boolean;
  error: string | null;
}

export interface ResultadoCliente {
  clienteId: string;
  clienteNombre: string;
  facturas: ResultadoFactura[];
}

/** Conteos de todas las facturas, sin filtros. */
export interface ResumenGlobal {
  total: number;
  porEstado: Record<EstadoFactura, number>;
  pendientes: number;
  clientesConPendientes: number;
}

/** Respuesta de GET /api/facturas. */
export interface ResultadoBusqueda {
  facturas: Factura[];
  resumen: ResumenGlobal;
}

/** Vacío = todos. */
export interface FiltrosFacturas {
  clienteId: string;
  estado: string;
}

export const SIN_FILTROS: FiltrosFacturas = { clienteId: '', estado: '' };

export interface NuevoCliente {
  nombre: string;
  email: string;
}

export interface NuevaFactura {
  numero: string;
  valor: number;
  // AAAA-MM-DD
  fechaVencimiento: string;
  estado: EstadoFactura;
}
