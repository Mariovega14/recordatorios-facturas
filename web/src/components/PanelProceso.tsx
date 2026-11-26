import type { ResumenGlobal } from '../api/tipos';
import type { EnvioRecordatorios } from '../hooks/useEnvioRecordatorios';

interface Props {
  resumen: ResumenGlobal | null;
  envio: EnvioRecordatorios;
}

const plural = (n: number, singular: string, varios: string) => `${n} ${n === 1 ? singular : varios}`;

/** Envía el recordatorio de todas las facturas pendientes, pidiendo confirmación antes. */
export function PanelProceso({ resumen, envio }: Props) {
  const pendientes = resumen?.pendientes ?? 0;
  const clientes = resumen?.clientesConPendientes ?? 0;

  const enviarATodos = () => {
    const confirmado = window.confirm(
      `Se enviará un correo por cada una de las ${plural(pendientes, 'factura pendiente', 'facturas pendientes')} ` +
        `de ${plural(clientes, 'cliente', 'clientes')}. ¿Deseas continuar?`,
    );
    if (confirmado) {
      void envio.enviarATodos();
    }
  };

  return (
    <section className="panel" aria-labelledby="titulo-proceso">
      <div className="panel__encabezado">
        <div>
          <h2 id="titulo-proceso">Recordatorios pendientes</h2>
          <p className="ayuda">
            {!resumen
              ? 'Cargando…'
              : pendientes === 0
                ? 'No hay facturas pendientes de recordatorio.'
                : `${plural(pendientes, 'factura pendiente', 'facturas pendientes')} de ${plural(clientes, 'cliente', 'clientes')}. También puedes enviar el recordatorio de una sola factura desde la tabla.`}
          </p>
        </div>
        <button
          className="boton boton--primario"
          onClick={enviarATodos}
          disabled={envio.enCurso !== null || pendientes === 0}
        >
          {envio.enCurso?.tipo === 'todos' ? 'Enviando…' : 'Enviar recordatorio a todos'}
        </button>
      </div>
    </section>
  );
}
