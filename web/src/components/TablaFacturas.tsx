import type { Factura } from '../api/tipos';
import type { EnvioEnCurso } from '../hooks/useEnvioRecordatorios';
import { describirPlazo, formatearFecha, formatearValor } from '../formato';
import { EstadoBadge } from './EstadoBadge';

interface Props {
  facturas: Factura[];
  envioEnCurso: EnvioEnCurso;
  onEnviarRecordatorio: (facturaId: string) => void;
}

/** En el celular se ve como fichas (ver data-etiqueta en el CSS). */
export function TablaFacturas({ facturas, envioEnCurso, onEnviarRecordatorio }: Props) {
  if (facturas.length === 0) {
    return <p className="vacio">No hay facturas para mostrar.</p>;
  }

  return (
    <div className="tabla-contenedor">
      <table className="tabla">
        <thead>
          <tr>
            <th scope="col">Cliente</th>
            <th scope="col">Número</th>
            <th scope="col" className="numero">Valor</th>
            <th scope="col">Vencimiento</th>
            <th scope="col">Estado</th>
            <th scope="col" className="accion">Acción</th>
          </tr>
        </thead>
        <tbody>
          {facturas.map((f) => {
            const enviandoEsta = envioEnCurso?.tipo === 'factura' && envioEnCurso.facturaId === f.id;
            const urgente = f.puedeAvanzar && f.diasParaVencer <= 1;
            return (
              <tr key={f.id}>
                <td className="tabla__cliente" data-etiqueta="Cliente">{f.clienteNombre}</td>
                <td className="mono" data-etiqueta="Número">{f.numero}</td>
                <td className="numero" data-etiqueta="Valor">{formatearValor(f.valor)}</td>
                <td data-etiqueta="Vencimiento">
                  <span className="vencimiento">
                    {formatearFecha(f.fechaVencimiento)}
                    <span className={urgente ? 'vencimiento__plazo vencimiento__plazo--urgente' : 'vencimiento__plazo'}>
                      {describirPlazo(f.diasParaVencer)}
                    </span>
                  </span>
                </td>
                <td data-etiqueta="Estado">
                  <EstadoBadge estado={f.estado} />
                </td>
                <td className="accion">
                  {f.puedeAvanzar ? (
                    <button
                      className="boton boton--fila"
                      onClick={() => onEnviarRecordatorio(f.id)}
                      disabled={envioEnCurso !== null}
                      aria-label={`Enviar recordatorio de la factura ${f.numero}`}
                    >
                      {enviandoEsta ? 'Enviando…' : 'Enviar recordatorio'}
                    </button>
                  ) : (
                    <span className="sin-accion" title="Solo las facturas en primer o segundo recordatorio reciben avisos">
                      —
                    </span>
                  )}
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}
