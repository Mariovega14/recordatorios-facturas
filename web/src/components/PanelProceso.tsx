import type { ResumenGlobal } from '../api/tipos';
import type { EnvioRecordatorios } from '../hooks/useEnvioRecordatorios';

interface Props {
  resumen: ResumenGlobal | null;
  envio: EnvioRecordatorios;
}

const plural = (n: number, singular: string, varios: string) => `${n} ${n === 1 ? singular : varios}`;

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
    <section className="panel" aria-labelledby="titulo-proceso">
      <div className="panel__encabezado">
        <div>
          <h2 id="titulo-proceso">Recordatorios</h2>
          <p className="ayuda">
            Cada día se envían solos los avisos que tocan: 2 días antes del vencimiento (primer recordatorio),
            1 día antes (segundo recordatorio) y el día del vencimiento (desactivación).
          </p>
          <p className="ayuda">
            {!resumen
              ? 'Cargando…'
              : pendientes === 0
                ? 'No hay facturas en recordatorio.'
                : `${plural(pendientes, 'factura', 'facturas')} en recordatorio de ${plural(clientes, 'cliente', 'clientes')}.`}
          </p>
        </div>
        <div className="panel__acciones">
          <button className="boton" onClick={() => void envio.revisarVencimientos()} disabled={ocupado}>
            {envio.enCurso?.tipo === 'revision' ? 'Revisando…' : 'Revisar vencimientos ahora'}
          </button>
          <button className="boton boton--primario" onClick={enviarATodos} disabled={ocupado || pendientes === 0}>
            {envio.enCurso?.tipo === 'todos' ? 'Enviando…' : 'Enviar recordatorio a todos'}
          </button>
        </div>
      </div>
    </section>
  );
}
