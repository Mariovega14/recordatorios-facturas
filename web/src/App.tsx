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

const fechaDeHoy = new Intl.DateTimeFormat('es-CO', { weekday: 'long', day: 'numeric', month: 'long' }).format(new Date());

export default function App() {
  // Una sola fuente de datos: GET /api/facturas alimenta indicadores, panel y tabla a la vez.
  const datos = useFacturas();
  // Enviar un recordatorio solo cambia facturas: se refresca solo /api/facturas.
  const envio = useEnvioRecordatorios(datos.refrescarFacturas);
  const [clienteRecienCreadoId, setClienteRecienCreadoId] = useState('');

  const hayFiltros = Boolean(datos.filtrosAplicados.clienteId || datos.filtrosAplicados.estado);

  return (
    <>
      <header className="barra">
        <div className="barra__contenido">
          <div className="marca">
            <span className="marca__simbolo" aria-hidden="true" />
            <span className="marca__nombre">Cobranza</span>
          </div>
          <span className="barra__fecha">{fechaDeHoy}</span>
        </div>
      </header>

      <main className="pagina">
        <div className="cabecera">
          <p className="antetitulo">Facturación</p>
          <h1>Recordatorios de facturas</h1>
          <p className="cabecera__bajada">
            Seguimiento de vencimientos y avisos de cobro enviados por correo a cada cliente.
          </p>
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

        <section className="seccion" aria-labelledby="titulo-facturas">
          <div className="seccion__encabezado">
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

        <section className="seccion" aria-labelledby="titulo-prueba">
          <div className="seccion__encabezado">
            <div>
              <h2 id="titulo-prueba">Pruébalo con tu propio correo</h2>
              <p className="ayuda">
                Crea un cliente con tu correo y agrégale una factura en primer recordatorio. Pulsa "Enviar
                recordatorio" en su fila, o "Revisar vencimientos ahora" si vence mañana o antes: el aviso te
                llegará a tu bandeja.
              </p>
            </div>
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
