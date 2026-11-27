import type {
  Cliente,
  FacturaCreada,
  FiltrosFacturas,
  NuevaFactura,
  NuevoCliente,
  ResultadoBusqueda,
  ResultadoCliente,
} from './tipos';

/** Para cancelar peticiones que ya no sirven. */
export interface OpcionesPeticion {
  signal?: AbortSignal;
}

/** Lo que la pantalla necesita del backend. En los tests se usa FakeFacturasApi. */
export interface FacturasApi {
  listarClientes(opciones?: OpcionesPeticion): Promise<Cliente[]>;
  // Trae la tabla y el resumen en una sola llamada.
  listarFacturas(filtros?: FiltrosFacturas, opciones?: OpcionesPeticion): Promise<ResultadoBusqueda>;
  enviarRecordatorioATodos(): Promise<ResultadoCliente[]>;
  enviarRecordatorio(facturaId: string): Promise<ResultadoCliente>;
  revisarVencimientos(): Promise<ResultadoCliente[]>;
  crearCliente(cliente: NuevoCliente): Promise<Cliente>;
  crearFactura(clienteId: string, factura: NuevaFactura): Promise<FacturaCreada>;
}
