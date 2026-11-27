import type { ResumenGlobal } from '../api/tipos';
import type { EnvioRecordatorios } from '../hooks/useEnvioRecordatorios';

interface Props {
  resumen: ResumenGlobal | null;
  envio: EnvioRecordatorios;
}

const plural = (n: number, singular: string, varios: string) => `${n} ${n === 1 ? singular : varios}`;

/** Los pasos del calendario de cobro, tal como los define la política del backend. */
const PASOS = [
  { cuando: '1 día antes del vencimiento', que: 'Primer → segundo recordatorio' },
  { cuando: 'Día del vencimiento', que: 'Segundo recordatorio → desactivada' },
];

/**
 * Acciones globales: la revisión de vencimientos (la misma que corre sola cada día)
 * y el envío manual a todas las facturas en recordatorio, con confirmación.
 */
export function PanelProceso({ resumen, envio }: Props) {
  const pendientes = resumen?.pendientes ?? 0;
  const clientes = resumen?.clientesConPendientes ?? 0;
  const ocupado = envio.enCurso !== null;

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
    <section className="panel-cobro" aria-labelledby="titulo-proceso">
      <div className="panel-cobro__texto">
        <h2 id="titulo-proceso">Recordatorios</h2>
        <p className="ayuda">
          Cada día se revisan las facturas en primer o segundo recordatorio y se envía el aviso que corresponde según
          su vencimiento.{' '}
          {!resumen
            ? 'Cargando…'
            : pendientes === 0
              ? 'No hay facturas en recordatorio.'
              : `Hoy hay ${plural(pendientes, 'factura', 'facturas')} en recordatorio de ${plural(clientes, 'cliente', 'clientes')}.`}
        </p>
        <ol className="calendario" aria-label="Calendario de avisos">
          {PASOS.map((paso, i) => (
            <li key={paso.que} className="calendario__paso">
              <span className="calendario__numero">{i + 1}</span>
              <span className="calendario__cuando">{paso.cuando}</span>
              <span className="calendario__que">{paso.que}</span>
            </li>
          ))}
        </ol>
      </div>
      <div className="panel-cobro__acciones">
        <button className="boton boton--primario" onClick={enviarATodos} disabled={ocupado || pendientes === 0}>
          {envio.enCurso?.tipo === 'todos' ? 'Enviando…' : 'Enviar recordatorio a todos'}
        </button>
        <button className="boton" onClick={() => void envio.revisarVencimientos()} disabled={ocupado}>
          {envio.enCurso?.tipo === 'revision' ? 'Revisando…' : 'Revisar vencimientos ahora'}
        </button>
      </div>
    </section>
  );
}
