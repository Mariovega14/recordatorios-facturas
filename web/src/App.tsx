import { useState } from 'react';
import { Filtros } from './components/Filtros';
import { FormularioCliente } from './components/FormularioCliente';
import { FormularioFactura } from './components/FormularioFactura';
import { PanelProceso } from './components/PanelProceso';
import { ResultadoEnvio } from './components/ResultadoEnvio';
import { TablaFacturas } from './components/TablaFacturas';
import { TarjetasResumen } from './components/TarjetasResumen';
import { useEnvioRecordatorios } from './hooks/useEnvioRecordatorios';
import { useFacturas } from './hooks/useFacturas';

export default function App() {
  // Una sola fuente de datos: GET /api/facturas alimenta tarjetas, panel y tabla a la vez.
  const datos = useFacturas();
  // Enviar un recordatorio solo cambia facturas: se refresca solo /api/facturas.
  const envio = useEnvioRecordatorios(datos.refrescarFacturas);
  const [clienteRecienCreadoId, setClienteRecienCreadoId] = useState('');

  const hayFiltros = Boolean(datos.filtrosAplicados.clienteId || datos.filtrosAplicados.estado);

  return (
    <>
      <header className="barra">
        <div className="barra__contenido">
          <span className="barra__logo" aria-hidden="true" />
          <span className="barra__marca">Facturación</span>
        </div>
      </header>

      <main className="pagina">
        <div className="cabecera">
          <h1>Recordatorios de facturas</h1>
          <p>Resumen de todas las facturas y envío de recordatorios por correo.</p>
        </div>

        {datos.error && (
          <p role="alert" className="alerta alerta--error">
            {datos.error}{' '}
            <button className="boton boton--enlace" onClick={() => void datos.recargarTodo()}>
              Reintentar
            </button>
          </p>
        )}

        <TarjetasResumen resumen={datos.resumen} />

        <PanelProceso resumen={datos.resumen} envio={envio} />

        <section className="panel" aria-labelledby="titulo-facturas">
          <div className="panel__encabezado">
            <div>
              <h2 id="titulo-facturas">Facturas</h2>
              <p className="ayuda">
                {datos.cargando
                  ? 'Buscando…'
                  : `${datos.facturas.length} ${datos.facturas.length === 1 ? 'factura' : 'facturas'}${hayFiltros ? ' con los filtros aplicados' : ''}`}
              </p>
            </div>
            <Filtros clientes={datos.clientes} buscando={datos.cargando} onBuscar={(f) => void datos.buscar(f)} />
          </div>
          <ResultadoEnvio resultados={envio.resultados} error={envio.error} esRevision={envio.origen === 'revision'} />
          {datos.cargando && datos.facturas.length === 0 ? (
            <p className="vacio">Cargando facturas…</p>
          ) : (
            <TablaFacturas
              facturas={datos.facturas}
              envioEnCurso={envio.enCurso}
              onEnviarRecordatorio={(facturaId) => void envio.enviarFactura(facturaId)}
            />
          )}
        </section>

        <section className="panel" aria-labelledby="titulo-prueba">
          <div>
            <h2 id="titulo-prueba">Pruébalo con tu propio correo</h2>
            <p className="ayuda">
              Crea un cliente con tu correo y agrégale una factura que venza en 2 días o menos. Pulsa "Revisar
              vencimientos ahora" o "Enviar recordatorio" en su fila: el aviso te llegará a tu bandeja.
            </p>
          </div>
          <div className="formularios">
            <FormularioCliente
              onCreado={async (cliente) => {
                setClienteRecienCreadoId(cliente.id);
                // Un cliente nuevo no tiene facturas: solo cambia la lista de clientes.
                await datos.refrescarClientes();
              }}
            />
            <FormularioFactura
              clientes={datos.clientes}
              clienteInicialId={clienteRecienCreadoId}
              onCreada={datos.refrescarFacturas}
            />
          </div>
        </section>
      </main>
    </>
  );
}
