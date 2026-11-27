import type { Factura } from '../api/tipos';
import type { EnvioEnCurso } from '../hooks/useEnvioRecordatorios';
import { describirPlazo, formatearFecha, formatearValor } from '../formato';
import { EstadoBadge } from './EstadoBadge';

interface Props {
  facturas: Factura[];
  envioEnCurso: EnvioEnCurso;
  onEnviarRecordatorio: (facturaId: string) => void;
}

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
            const urgente = f.estado !== 'desactivado' && f.diasParaVencer <= 2;
            return (
              <tr key={f.id}>
                <td>{f.clienteNombre}</td>
                <td>{f.numero}</td>
                <td className="numero">{formatearValor(f.valor)}</td>
                <td>
                  <span className="vencimiento">
                    {formatearFecha(f.fechaVencimiento)}
                    <span className={urgente ? 'vencimiento__plazo vencimiento__plazo--urgente' : 'vencimiento__plazo'}>
                      {describirPlazo(f.diasParaVencer)}
                    </span>
                  </span>
                </td>
                <td>
                  <EstadoBadge estado={f.estado} />
                </td>
                <td className="accion">
                  {f.puedeAvanzar ? (
                    <button
                      className="boton boton--pequeno"
                      onClick={() => onEnviarRecordatorio(f.id)}
                      disabled={envioEnCurso !== null}
                      aria-label={`Enviar recordatorio de la factura ${f.numero}`}
                    >
                      {enviandoEsta ? 'Enviando…' : 'Enviar recordatorio'}
                    </button>
                  ) : (
                    <span className="sin-accion" title="Esta factura no tiene un siguiente paso">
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
