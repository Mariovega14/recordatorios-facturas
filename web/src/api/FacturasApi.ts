import type {
  Cliente,
  FacturaCreada,
  FiltrosFacturas,
  NuevaFactura,
  NuevoCliente,
  ResultadoBusqueda,
  ResultadoCliente,
} from './tipos';

/** Permite cancelar una petición que ya no se necesita. */
export interface OpcionesPeticion {
  signal?: AbortSignal;
}

/**
 * Lo que la interfaz necesita del backend. Los componentes dependen de este contrato,
 * no de fetch, por eso en los tests se reemplaza por una implementación falsa.
 */
export interface FacturasApi {
  listarClientes(opciones?: OpcionesPeticion): Promise<Cliente[]>;
  /** Una sola llamada trae la tabla (filtrada por la API) y el resumen global de la página. */
  listarFacturas(filtros?: FiltrosFacturas, opciones?: OpcionesPeticion): Promise<ResultadoBusqueda>;
  enviarRecordatorioATodos(): Promise<ResultadoCliente[]>;
  enviarRecordatorio(facturaId: string): Promise<ResultadoCliente>;
  /** Ejecuta ahora la revisión automática de vencimientos (la misma que corre cada día). */
  revisarVencimientos(): Promise<ResultadoCliente[]>;
  crearCliente(cliente: NuevoCliente): Promise<Cliente>;
  crearFactura(clienteId: string, factura: NuevaFactura): Promise<FacturaCreada>;
}
