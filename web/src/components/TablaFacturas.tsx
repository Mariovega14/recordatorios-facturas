import { estaPendiente, type Factura } from '../api/tipos';
import type { EnvioEnCurso } from '../hooks/useEnvioRecordatorios';
import { formatearFecha, formatearValor } from '../formato';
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
            <th scope="col">Fecha de emisión</th>
            <th scope="col">Estado</th>
            <th scope="col" className="accion">Acción</th>
          </tr>
        </thead>
        <tbody>
          {facturas.map((f) => {
            const enviandoEsta = envioEnCurso?.tipo === 'factura' && envioEnCurso.facturaId === f.id;
            return (
              <tr key={f.id}>
                <td>{f.clienteNombre}</td>
                <td>{f.numero}</td>
                <td className="numero">{formatearValor(f.valor)}</td>
                <td>{formatearFecha(f.fechaEmision)}</td>
                <td>
                  <EstadoBadge estado={f.estado} />
                </td>
                <td className="accion">
                  {estaPendiente(f.estado) ? (
                    <button
                      className="boton boton--pequeno"
                      onClick={() => onEnviarRecordatorio(f.id)}
                      disabled={envioEnCurso !== null}
                      aria-label={`Enviar recordatorio de la factura ${f.numero}`}
                    >
                      {enviandoEsta ? 'Enviando…' : 'Enviar recordatorio'}
                    </button>
                  ) : (
                    <span className="sin-accion" title="Esta factura no tiene recordatorio pendiente">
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
