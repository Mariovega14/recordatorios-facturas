import { ETIQUETAS_ESTADO, type EstadoFactura } from '../api/tipos';

export function EstadoBadge({ estado }: { estado: EstadoFactura }) {
  return <span className={`badge badge--${estado}`}>{ETIQUETAS_ESTADO[estado] ?? estado}</span>;
}
