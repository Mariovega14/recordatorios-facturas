import { ESTADOS, ETIQUETAS_ESTADO, type ResumenGlobal } from '../api/tipos';

/** Cantidad de facturas por estado, tal como la calcula la API. */
export function TarjetasResumen({ resumen }: { resumen: ResumenGlobal | null }) {
  return (
    <section className="tarjetas" aria-label="Resumen por estado">
      <article className="tarjeta tarjeta--total">
        <span className="tarjeta__cantidad" data-testid="cantidad-total">
          {resumen?.total ?? '–'}
        </span>
        <span className="tarjeta__etiqueta">Total de facturas</span>
      </article>
      {ESTADOS.map((estado) => (
        <article key={estado} className={`tarjeta tarjeta--${estado}`}>
          <span className="tarjeta__cantidad" data-testid={`cantidad-${estado}`}>
            {resumen?.porEstado[estado] ?? '–'}
          </span>
          <span className="tarjeta__etiqueta">{ETIQUETAS_ESTADO[estado]}</span>
        </article>
      ))}
    </section>
  );
}
