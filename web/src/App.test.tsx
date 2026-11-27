import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { FacturasApiProvider } from './api/FacturasApiContext';
import type { Cliente, Factura } from './api/tipos';
import App from './App';
import { FakeFacturasApi } from './test/FakeFacturasApi';

const clientes: Cliente[] = [
  { id: 'c1', nombre: 'Comercial Andina', email: 'andina@correo.com' },
  { id: 'c2', nombre: 'Distribuidora del Valle', email: 'valle@correo.com' },
];

const base = { fechaEmision: '2026-11-01T00:00:00Z', puedeAvanzar: true };

// f1 vence mañana (le toca el segundo recordatorio), f2 vence en 10 días (nada todavía) y f3 vence hoy (se desactiva).
const facturas: Factura[] = [
  { ...base, id: 'f1', clienteId: 'c1', clienteNombre: 'Comercial Andina', numero: 'FAC-1001', valor: 1000, fechaVencimiento: '2026-12-02T00:00:00Z', diasParaVencer: 1, estado: 'primerrecordatorio' },
  { ...base, id: 'f2', clienteId: 'c1', clienteNombre: 'Comercial Andina', numero: 'FAC-1002', valor: 2000, fechaVencimiento: '2026-12-11T00:00:00Z', diasParaVencer: 10, estado: 'activo' },
  { ...base, id: 'f3', clienteId: 'c2', clienteNombre: 'Distribuidora del Valle', numero: 'FAC-2001', valor: 3000, fechaVencimiento: '2026-12-01T00:00:00Z', diasParaVencer: 0, estado: 'segundorecordatorio' },
];

let api: FakeFacturasApi;

function renderApp() {
  render(
    <FacturasApiProvider api={api}>
      <App />
    </FacturasApiProvider>,
  );
}

const filasDeLaTabla = () => within(screen.getByRole('table')).getAllByRole('row').slice(1);

describe('Pantalla de recordatorios de facturas', () => {
  beforeEach(() => {
    api = new FakeFacturasApi(clientes, facturas.map((f) => ({ ...f })));
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('la tabla muestra las facturas recibidas', async () => {
    renderApp();

    expect(await screen.findByText('FAC-1001')).toBeInTheDocument();
    expect(filasDeLaTabla()).toHaveLength(3);
    expect(screen.getByText('FAC-2001')).toBeInTheDocument();
    expect(screen.getByTestId('cantidad-primerrecordatorio')).toHaveTextContent('1');
  });

  it('el filtro se envía a la API al pulsar Buscar y la tabla muestra lo que devuelve', async () => {
    renderApp();
    await screen.findByText('FAC-1001');
    const buscador = screen.getByRole('search', { name: 'Buscar facturas' });

    await userEvent.selectOptions(within(buscador).getByLabelText('Estado'), 'activo');

    // Elegir un filtro no filtra nada por sí solo: el frontend no filtra.
    expect(filasDeLaTabla()).toHaveLength(3);

    await userEvent.click(within(buscador).getByRole('button', { name: 'Buscar' }));

    await waitFor(() => expect(filasDeLaTabla()).toHaveLength(1));
    expect(api.busquedas[api.busquedas.length - 1]).toEqual({ clienteId: '', estado: 'activo' });
    expect(screen.getByText('FAC-1002')).toBeInTheDocument();
    expect(screen.queryByText('FAC-1001')).not.toBeInTheDocument();
    // El resumen sigue mostrando el total de todas las facturas.
    expect(screen.getByTestId('cantidad-primerrecordatorio')).toHaveTextContent('1');
  });

  it('filtra por cliente en la API y Limpiar vuelve a mostrar todas', async () => {
    renderApp();
    await screen.findByText('FAC-1001');
    const buscador = screen.getByRole('search', { name: 'Buscar facturas' });

    await userEvent.selectOptions(within(buscador).getByLabelText('Cliente'), 'c2');
    await userEvent.click(within(buscador).getByRole('button', { name: 'Buscar' }));

    await waitFor(() => expect(filasDeLaTabla()).toHaveLength(1));
    expect(api.busquedas[api.busquedas.length - 1]).toEqual({ clienteId: 'c2', estado: '' });
    expect(screen.getByText('FAC-2001')).toBeInTheDocument();

    await userEvent.click(within(buscador).getByRole('button', { name: 'Limpiar' }));

    await waitFor(() => expect(filasDeLaTabla()).toHaveLength(3));
    expect(within(buscador).getByLabelText('Cliente')).toHaveValue('');
  });

  it('el botón "enviar a todos" pide confirmación, muestra el resultado y refresca la tabla', async () => {
    const confirmar = vi.spyOn(window, 'confirm').mockReturnValue(true);
    renderApp();
    await screen.findByText('FAC-1001');

    await userEvent.click(screen.getByRole('button', { name: 'Enviar recordatorio a todos' }));

    expect(confirmar).toHaveBeenCalledWith(expect.stringContaining('2 facturas pendientes de 2 clientes'));
    expect(await screen.findByText(/Se enviaron 2 recordatorios/)).toBeInTheDocument();
    await waitFor(() => expect(screen.getByTestId('cantidad-desactivado')).toHaveTextContent('1'));
    expect(screen.getByTestId('cantidad-segundorecordatorio')).toHaveTextContent('1');
    expect(screen.getByTestId('cantidad-primerrecordatorio')).toHaveTextContent('0');
  });

  it('si no se confirma, no se envía ningún recordatorio', async () => {
    vi.spyOn(window, 'confirm').mockReturnValue(false);
    renderApp();
    await screen.findByText('FAC-1001');

    await userEvent.click(screen.getByRole('button', { name: 'Enviar recordatorio a todos' }));

    expect(screen.getByTestId('cantidad-primerrecordatorio')).toHaveTextContent('1');
    expect(screen.queryByText(/Se enviaron/)).not.toBeInTheDocument();
  });

  it('el botón de una fila envía solo el recordatorio de esa factura', async () => {
    renderApp();
    await screen.findByText('FAC-1001');

    await userEvent.click(screen.getByRole('button', { name: 'Enviar recordatorio de la factura FAC-1001' }));

    expect(await screen.findByText('Se envió 1 recordatorio y se actualizó el estado.')).toBeInTheDocument();
    expect(api.enviosIndividuales).toEqual(['f1']);
    await waitFor(() => expect(screen.getByTestId('cantidad-segundorecordatorio')).toHaveTextContent('2'));
    expect(screen.getByTestId('cantidad-primerrecordatorio')).toHaveTextContent('0');
  });

  it('el botón de enviar recordatorio aparece en toda factura con siguiente paso, y no en las desactivadas', async () => {
    api.facturas.push({
      ...base,
      id: 'f9',
      clienteId: 'c2',
      clienteNombre: 'Distribuidora del Valle',
      numero: 'FAC-2009',
      valor: 500,
      fechaVencimiento: '2026-11-01T00:00:00Z',
      diasParaVencer: -30,
      estado: 'desactivado',
      puedeAvanzar: false,
    });
    renderApp();
    await screen.findByText('FAC-1001');

    expect(screen.getByRole('button', { name: 'Enviar recordatorio de la factura FAC-1001' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Enviar recordatorio de la factura FAC-2001' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Enviar recordatorio de la factura FAC-1002' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Enviar recordatorio de la factura FAC-2009' })).not.toBeInTheDocument();
  });

  it('el envío manual de una factura activa la pasa a primer recordatorio aunque no le toque por fecha', async () => {
    renderApp();
    await screen.findByText('FAC-1002');

    await userEvent.click(screen.getByRole('button', { name: 'Enviar recordatorio de la factura FAC-1002' }));

    expect(await screen.findByText('Se envió 1 recordatorio y se actualizó el estado.')).toBeInTheDocument();
    await waitFor(() => expect(screen.getByTestId('cantidad-primerrecordatorio')).toHaveTextContent('2'));
  });

  describe('vencimientos', () => {
    it('la tabla muestra cuánto falta para el vencimiento de cada factura', async () => {
      renderApp();
      await screen.findByText('FAC-1001');

      const fila = (numero: string) => screen.getByText(numero).closest('tr')!;
      expect(within(fila('FAC-1001')).getByText('vence mañana')).toBeInTheDocument();
      expect(within(fila('FAC-1002')).getByText('vence en 10 días')).toBeInTheDocument();
      expect(within(fila('FAC-2001')).getByText('vence hoy')).toBeInTheDocument();
    });

    it('"Revisar vencimientos ahora" envía solo los avisos que tocan hoy y refresca la tabla', async () => {
      renderApp();
      await screen.findByText('FAC-1001');

      await userEvent.click(screen.getByRole('button', { name: 'Revisar vencimientos ahora' }));

      expect(await screen.findByText(/Se enviaron 2 recordatorios/)).toBeInTheDocument();
      expect(api.llamadasRevision).toBe(1);
      await waitFor(() => expect(screen.getByTestId('cantidad-desactivado')).toHaveTextContent('1'));
      expect(screen.getByTestId('cantidad-segundorecordatorio')).toHaveTextContent('1');
      // FAC-1002 vence en 10 días: sigue activa.
      expect(screen.getByTestId('cantidad-activo')).toHaveTextContent('1');
    });

    it('si se revisa de nuevo el mismo día, no hay avisos por enviar', async () => {
      renderApp();
      await screen.findByText('FAC-1001');
      const revisar = screen.getByRole('button', { name: 'Revisar vencimientos ahora' });

      await userEvent.click(revisar);
      await screen.findByText(/Se enviaron 2 recordatorios/);
      await userEvent.click(revisar);

      expect(await screen.findByText('Revisión completada: hoy no había avisos por enviar.')).toBeInTheDocument();
    });

    it('el formulario de factura envía la fecha de vencimiento elegida', async () => {
      const crear = vi.spyOn(api, 'crearFactura');
      renderApp();
      await screen.findByText('FAC-1001');
      const form = screen.getByRole('form', { name: '2. Crea una factura' });

      await userEvent.selectOptions(within(form).getByLabelText('Cliente'), 'c1');
      await userEvent.type(within(form).getByLabelText('Número'), 'FAC-7');
      await userEvent.type(within(form).getByLabelText('Valor'), '100');
      const fecha = within(form).getByLabelText('Fecha de vencimiento');
      await userEvent.clear(fecha);
      await userEvent.type(fecha, '2026-12-24');
      await userEvent.click(within(form).getByRole('button', { name: 'Crear factura' }));

      await waitFor(() =>
        expect(crear).toHaveBeenCalledWith('c1', expect.objectContaining({ fechaVencimiento: '2026-12-24', estado: 'activo' })),
      );
    });
  });

  describe('cantidad de peticiones a la API', () => {
    it('al cargar la página hace 1 GET de clientes y 1 GET de facturas', async () => {
      renderApp();
      await screen.findByText('FAC-1001');

      expect(api.llamadasClientes).toBe(1);
      expect(api.busquedas).toHaveLength(1);
    });

    it('buscar y enviar un recordatorio piden solo /api/facturas', async () => {
      renderApp();
      await screen.findByText('FAC-1001');
      const buscador = screen.getByRole('search', { name: 'Buscar facturas' });

      await userEvent.click(within(buscador).getByRole('button', { name: 'Buscar' }));
      await waitFor(() => expect(api.busquedas).toHaveLength(2));

      await userEvent.click(screen.getByRole('button', { name: 'Enviar recordatorio de la factura FAC-1001' }));
      await screen.findByText('Se envió 1 recordatorio y se actualizó el estado.');
      await waitFor(() => expect(api.busquedas).toHaveLength(3));

      expect(api.llamadasClientes).toBe(1);
    });

    it('crear un cliente pide solo /api/clientes, y crear una factura solo /api/facturas', async () => {
      renderApp();
      await screen.findByText('FAC-1001');
      const formCliente = screen.getByRole('form', { name: '1. Crea tu cliente' });
      const formFactura = screen.getByRole('form', { name: '2. Crea una factura' });

      await userEvent.type(within(formCliente).getByLabelText('Nombre'), 'Evaluador');
      await userEvent.type(within(formCliente).getByLabelText('Correo'), 'evaluador@correo.com');
      await userEvent.click(within(formCliente).getByRole('button', { name: 'Crear cliente' }));
      await within(formCliente).findByRole('status');

      expect(api.llamadasClientes).toBe(2);
      expect(api.busquedas).toHaveLength(1);

      await waitFor(() => expect(within(formFactura).getByLabelText('Cliente')).toHaveValue('c3'));
      await userEvent.type(within(formFactura).getByLabelText('Número'), 'FAC-9001');
      await userEvent.type(within(formFactura).getByLabelText('Valor'), '500');
      await userEvent.click(within(formFactura).getByRole('button', { name: 'Crear factura' }));
      await screen.findByText('FAC-9001');

      expect(api.llamadasClientes).toBe(2);
      expect(api.busquedas).toHaveLength(2);
    });
  });

  it('un error de la API se muestra al usuario', async () => {
    api.error = 'No se pudo conectar con la API.';
    renderApp();

    const alertas = await screen.findAllByRole('alert');
    expect(alertas[0]).toHaveTextContent('No se pudo conectar con la API.');
  });

  it('permite crear un cliente propio y una factura para él', async () => {
    renderApp();
    await screen.findByText('FAC-1001');
    const formCliente = screen.getByRole('form', { name: '1. Crea tu cliente' });
    const formFactura = screen.getByRole('form', { name: '2. Crea una factura' });

    await userEvent.type(within(formCliente).getByLabelText('Nombre'), 'Evaluador');
    await userEvent.type(within(formCliente).getByLabelText('Correo'), 'evaluador@correo.com');
    await userEvent.click(within(formCliente).getByRole('button', { name: 'Crear cliente' }));
    expect(await within(formCliente).findByRole('status')).toHaveTextContent('Cliente Evaluador creado');

    await waitFor(() => expect(within(formFactura).getByLabelText('Cliente')).toHaveValue('c3'));
    await userEvent.type(within(formFactura).getByLabelText('Número'), 'FAC-9001');
    await userEvent.type(within(formFactura).getByLabelText('Valor'), '500');
    await userEvent.click(within(formFactura).getByRole('button', { name: 'Crear factura' }));

    expect(await screen.findByText('FAC-9001')).toBeInTheDocument();
    expect(filasDeLaTabla()).toHaveLength(4);
  });
});
