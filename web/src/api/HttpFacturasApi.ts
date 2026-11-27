import type { FacturasApi, OpcionesPeticion } from './FacturasApi';
import type {
  Cliente,
  FacturaCreada,
  FiltrosFacturas,
  NuevaFactura,
  NuevoCliente,
  ResultadoBusqueda,
  ResultadoCliente,
} from './tipos';

interface RespuestaApi<T> {
  exito: boolean;
  datos: T | null;
  error: string | null;
}

/** Implementación de FacturasApi que habla con la API .NET por HTTP. */
export class HttpFacturasApi implements FacturasApi {
  private readonly baseUrl: string;

  constructor(baseUrl: string) {
    this.baseUrl = baseUrl.replace(/\/+$/, '');
  }

  listarClientes(opciones?: OpcionesPeticion) {
    return this.pedir<Cliente[]>('GET', '/api/clientes', undefined, opciones);
  }

  listarFacturas(filtros?: FiltrosFacturas, opciones?: OpcionesPeticion) {
    const parametros = new URLSearchParams();
    if (filtros?.clienteId) parametros.set('clienteId', filtros.clienteId);
    if (filtros?.estado) parametros.set('estado', filtros.estado);
    const consulta = parametros.toString();
    return this.pedir<ResultadoBusqueda>('GET', `/api/facturas${consulta ? `?${consulta}` : ''}`, undefined, opciones);
  }

  enviarRecordatorioATodos() {
    return this.pedir<ResultadoCliente[]>('POST', '/api/recordatorios');
  }

  enviarRecordatorio(facturaId: string) {
    return this.pedir<ResultadoCliente>('POST', `/api/facturas/${encodeURIComponent(facturaId)}/recordatorio`);
  }

  revisarVencimientos() {
    return this.pedir<ResultadoCliente[]>('POST', '/api/vencimientos/revisar');
  }

  crearCliente(cliente: NuevoCliente) {
    return this.pedir<Cliente>('POST', '/api/clientes', cliente);
  }

  crearFactura(clienteId: string, factura: NuevaFactura) {
    return this.pedir<FacturaCreada>('POST', `/api/clientes/${encodeURIComponent(clienteId)}/facturas`, factura);
  }

  private async pedir<T>(metodo: string, ruta: string, cuerpo?: unknown, opciones?: OpcionesPeticion): Promise<T> {
    let respuesta: Response;
    try {
      respuesta = await fetch(`${this.baseUrl}${ruta}`, {
        method: metodo,
        headers: cuerpo ? { 'Content-Type': 'application/json' } : undefined,
        body: cuerpo ? JSON.stringify(cuerpo) : undefined,
        signal: opciones?.signal,
      });
    } catch (e) {
      // Una petición cancelada a propósito no es un error de conexión.
      if (opciones?.signal?.aborted) throw e;
      throw new Error('No se pudo conectar con la API. Verifica que esté en ejecución.');
    }

    const json = (await respuesta.json().catch(() => null)) as RespuestaApi<T> | null;
    if (!respuesta.ok || !json?.exito) {
      throw new Error(json?.error ?? `La API respondió con el código ${respuesta.status}.`);
    }
    return json.datos as T;
  }
}
