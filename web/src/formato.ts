const moneda = new Intl.NumberFormat('es-CO', { style: 'currency', currency: 'COP', maximumFractionDigits: 0 });
const fecha = new Intl.DateTimeFormat('es-CO', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' });

export const formatearValor = (valor: number) => moneda.format(valor);

export const formatearFecha = (iso: string) => fecha.format(new Date(iso));

/** Texto para los días que calcula la API: "vence en 3 días", "vence hoy", "venció hace 2 días". */
export function describirPlazo(diasParaVencer: number): string {
  if (diasParaVencer > 1) return `vence en ${diasParaVencer} días`;
  if (diasParaVencer === 1) return 'vence mañana';
  if (diasParaVencer === 0) return 'vence hoy';
  if (diasParaVencer === -1) return 'venció ayer';
  return `venció hace ${-diasParaVencer} días`;
}
