export const ESTADOS = ['activo', 'primerrecordatorio', 'segundorecordatorio', 'desactivado'] as const;

export type EstadoFactura = (typeof ESTADOS)[number];

export const ETIQUETAS_ESTADO: Record<EstadoFactura, string> = {
  activo: 'Activo',
  primerrecordatorio: 'Primer recordatorio',
  segundorecordatorio: 'Segundo recordatorio',
  desactivado: 'Desactivado',
};

/** Estados en los que la factura tiene un recordatorio pendiente de enviar. */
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
  /** Calculado por la API con la zona horaria del negocio: 0 vence hoy, negativo ya venció. */
  diasParaVencer: number;
  estado: EstadoFactura;
  /** La API indica si tiene un siguiente paso, es decir, si admite un recordatorio manual. */
  puedeAvanzar: boolean;
}

/** Factura recién creada, tal como la devuelve POST /api/clientes/{id}/facturas. */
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

/** Conteos globales calculados por la API; no dependen de los filtros de la búsqueda. */
export interface ResumenGlobal {
  total: number;
  porEstado: Record<EstadoFactura, number>;
  pendientes: number;
  clientesConPendientes: number;
}

/** Respuesta única de GET /api/facturas: la tabla filtrada y el resumen de toda la página. */
export interface ResultadoBusqueda {
  facturas: Factura[];
  resumen: ResumenGlobal;
}

/** Filtros que se envían a la API. Vacío significa "todos". */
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
  /** Fecha en formato AAAA-MM-DD. */
  fechaVencimiento: string;
  estado: EstadoFactura;
}
