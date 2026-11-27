import type { ResultadoCliente } from '../api/tipos';
import { EstadoBadge } from './EstadoBadge';

interface Props {
  resultados: ResultadoCliente[] | null;
  error: string | null;
  // Cambia el texto cuando no hubo avisos en la revisión.
  esRevision?: boolean;
}

/** Resultado del último envío. */
export function ResultadoEnvio({ resultados, error, esRevision = false }: Props) {
  if (error) {
    return (
      <p role="alert" className="alerta alerta--error">
        {error}
      </p>
    );
  }

  if (!resultados) {
    return null;
  }

  const procesadas = resultados.flatMap((r) => r.facturas.map((f) => ({ ...f, clienteNombre: r.clienteNombre })));
  const exitosas = procesadas.filter((f) => f.correoEnviado && !f.error).length;

  return (
    <div className="resultado" aria-live="polite">
      <p className="resultado__resumen">
        {procesadas.length === 0
          ? esRevision
            ? 'Revisión completada: hoy no había avisos por enviar.'
            : 'No había facturas pendientes de recordatorio.'
          : exitosas === procesadas.length
            ? `${exitosas === 1 ? 'Se envió 1 recordatorio' : `Se enviaron ${exitosas} recordatorios`} y se actualizó el estado.`
            : `Se enviaron ${exitosas} de ${procesadas.length} recordatorios. Revisa los errores.`}
      </p>
      <ul className="resultado__lista">
        {procesadas.map((f) => (
          <li key={f.facturaId} className={f.error ? 'resultado__item resultado__item--error' : 'resultado__item'}>
            <strong>{f.numero}</strong> · {f.clienteNombre} · <EstadoBadge estado={f.estadoAnterior} /> →{' '}
            <EstadoBadge estado={f.estadoNuevo} />
            {f.error && <span className="resultado__error">{f.error}</span>}
          </li>
        ))}
      </ul>
    </div>
  );
}
