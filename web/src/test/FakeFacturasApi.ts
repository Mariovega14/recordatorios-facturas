import type { FacturasApi } from '../api/FacturasApi';
import {
  ESTADOS,
  estaPendiente,
  type Cliente,
  type EstadoFactura,
  type Factura,
  type FiltrosFacturas,
  type NuevaFactura,
  type NuevoCliente,
  type ResultadoBusqueda,
  type ResultadoCliente,
} from '../api/tipos';

// Igual que la política del backend.
const SIGUIENTE = {
  primerrecordatorio: 'segundorecordatorio',
  segundorecordatorio: 'desactivado',
} as const;

const UMBRAL_DIAS = { primerrecordatorio: 1, segundorecordatorio: 0 } as const;

// API falsa en memoria para los tests.
export class FakeFacturasApi implements FacturasApi {
  clientes: Cliente[];
  facturas: Factura[];
  error: string | null = null;

  constructor(clientes: Cliente[], facturas: Factura[]) {
    this.clientes = [...clientes];
    this.facturas = [...facturas];
  }

  // Para comprobar que no se repiten peticiones.
  llamadasClientes = 0;

  async listarClientes() {
    this.llamadasClientes++;
    this.fallarSiCorresponde();
    return [...this.clientes];
  }

  // Una entrada por cada GET /api/facturas.
  busquedas: (FiltrosFacturas | undefined)[] = [];

  async listarFacturas(filtros?: FiltrosFacturas): Promise<ResultadoBusqueda> {
    this.busquedas.push(filtros);
    this.fallarSiCorresponde();
    const facturas = this.facturas
      .filter((f) => !filtros?.clienteId || f.clienteId === filtros.clienteId)
      .filter((f) => !filtros?.estado || f.estado === filtros.estado)
      .map((f) => ({ ...f }));

    const porEstado = Object.fromEntries(
      ESTADOS.map((e) => [e, this.facturas.filter((f) => f.estado === e).length]),
    ) as Record<EstadoFactura, number>;
    const pendientes = this.facturas.filter((f) => estaPendiente(f.estado));

    return {
      facturas,
      resumen: {
        total: this.facturas.length,
        porEstado,
        pendientes: pendientes.length,
        clientesConPendientes: new Set(pendientes.map((f) => f.clienteId)).size,
      },
    };
  }

  enviosIndividuales: string[] = [];

  async enviarRecordatorioATodos() {
    this.fallarSiCorresponde();
    return this.clientes.map((c) => this.procesar(c, (f) => estaPendiente(f.estado)));
  }

  async enviarRecordatorio(facturaId: string) {
    this.fallarSiCorresponde();
    this.enviosIndividuales.push(facturaId);
    const factura = this.facturas.find((f) => f.id === facturaId)!;
    const cliente = this.clientes.find((c) => c.id === factura.clienteId)!;
    return this.procesar(cliente, (f) => f.id === facturaId);
  }

  llamadasRevision = 0;
  private avisadasHoy = new Set<string>();

  // Revisión diaria: máximo un aviso por factura.
  async revisarVencimientos() {
    this.llamadasRevision++;
    this.fallarSiCorresponde();
    const tocaHoy = (f: Factura) =>
      f.estado in UMBRAL_DIAS &&
      !this.avisadasHoy.has(f.id) &&
      f.diasParaVencer <= UMBRAL_DIAS[f.estado as keyof typeof UMBRAL_DIAS];

    return this.clientes
      .map((c) => this.procesar(c, tocaHoy))
      .filter((r) => r.facturas.length > 0);
  }

  async crearCliente(nuevo: NuevoCliente) {
    this.fallarSiCorresponde();
    const cliente = { id: `c${this.clientes.length + 1}`, ...nuevo };
    this.clientes.push(cliente);
    return cliente;
  }

  async crearFactura(clienteId: string, nueva: NuevaFactura) {
    this.fallarSiCorresponde();
    const cliente = this.clientes.find((c) => c.id === clienteId)!;
    const factura: Factura = {
      id: `f${this.facturas.length + 1}`,
      clienteId,
      clienteNombre: cliente.nombre,
      fechaEmision: '2026-11-25T00:00:00Z',
      numero: nueva.numero,
      valor: nueva.valor,
      estado: nueva.estado,
      fechaVencimiento: `${nueva.fechaVencimiento}T00:00:00Z`,
      diasParaVencer: 7,
      puedeAvanzar: nueva.estado in SIGUIENTE,
    };
    this.facturas.push(factura);
    return factura;
  }

  private procesar(cliente: Cliente, incluir: (f: Factura) => boolean): ResultadoCliente {
    const resultados = this.facturas
      .filter((f) => f.clienteId === cliente.id && f.estado in SIGUIENTE && incluir(f))
      .map((f) => {
        const estadoAnterior = f.estado as keyof typeof SIGUIENTE;
        f.estado = SIGUIENTE[estadoAnterior];
        f.puedeAvanzar = f.estado in SIGUIENTE;
        this.avisadasHoy.add(f.id);
        return { facturaId: f.id, numero: f.numero, estadoAnterior, estadoNuevo: f.estado, correoEnviado: true, error: null };
      });
    return { clienteId: cliente.id, clienteNombre: cliente.nombre, facturas: resultados };
  }

  private fallarSiCorresponde() {
    if (this.error) throw new Error(this.error);
  }
}
