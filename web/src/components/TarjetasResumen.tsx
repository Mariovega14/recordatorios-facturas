import { ESTADOS, ETIQUETAS_ESTADO, type ResumenGlobal } from '../api/tipos';

/** Indicadores por estado, tal como los calcula la API. */
export function TarjetasResumen({ resumen }: { resumen: ResumenGlobal | null }) {
  return (
    <section className="indicadores" aria-label="Resumen por estado">
      <article className="indicador indicador--total">
        <span className="indicador__etiqueta">Total de facturas</span>
        <span className="indicador__cifra" data-testid="cantidad-total">
          {resumen?.total ?? '–'}
        </span>
      </article>
      {ESTADOS.map((estado) => (
        <article key={estado} className="indicador">
          <span className={`indicador__etiqueta punto punto--${estado}`}>{ETIQUETAS_ESTADO[estado]}</span>
          <span className="indicador__cifra" data-testid={`cantidad-${estado}`}>
            {resumen?.porEstado[estado] ?? '–'}
          </span>
        </article>
      ))}
    </section>
  );
}
