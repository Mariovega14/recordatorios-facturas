import { ETIQUETAS_ESTADO, type EstadoFactura } from '../api/tipos';

/** Estado con su punto de color. */
export function EstadoBadge({ estado }: { estado: EstadoFactura }) {
  return <span className={`estado punto punto--${estado}`}>{ETIQUETAS_ESTADO[estado] ?? estado}</span>;
}
