import { ETIQUETAS_ESTADO, type EstadoFactura } from '../api/tipos';

/** Estado como texto con un punto de color discreto. */
export function EstadoBadge({ estado }: { estado: EstadoFactura }) {
  return <span className={`estado punto punto--${estado}`}>{ETIQUETAS_ESTADO[estado] ?? estado}</span>;
}
