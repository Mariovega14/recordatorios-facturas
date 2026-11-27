import { useState } from 'react';
import { useFacturasApi } from '../api/FacturasApiContext';
import type { ResultadoCliente } from '../api/tipos';
import { mensajeDeError } from '../errores';

/** Qué se está ejecutando: envío a todos, envío de una factura, revisión de vencimientos o nada. */
export type EnvioEnCurso =
  | { tipo: 'todos' }
  | { tipo: 'factura'; facturaId: string }
  | { tipo: 'revision' }
  | null;

export interface EnvioRecordatorios {
  enCurso: EnvioEnCurso;
  /** Qué produjo los resultados mostrados, para explicarlos bien (por ejemplo, revisión sin avisos). */
  origen: NonNullable<EnvioEnCurso>['tipo'] | null;
  resultados: ResultadoCliente[] | null;
  error: string | null;
  enviarATodos: () => Promise<void>;
  enviarFactura: (facturaId: string) => Promise<void>;
  revisarVencimientos: () => Promise<void>;
}

/** Envía recordatorios (a todos, a una factura o los que tocan por vencimiento) y refresca los datos al terminar. */
export function useEnvioRecordatorios(alTerminar: () => Promise<void> | void): EnvioRecordatorios {
  const api = useFacturasApi();
  const [enCurso, setEnCurso] = useState<EnvioEnCurso>(null);
  const [origen, setOrigen] = useState<EnvioRecordatorios['origen']>(null);
  const [resultados, setResultados] = useState<ResultadoCliente[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  const ejecutar = async (envio: NonNullable<EnvioEnCurso>, accion: () => Promise<ResultadoCliente[]>) => {
    setEnCurso(envio);
    setOrigen(envio.tipo);
    setError(null);
    setResultados(null);
    try {
      setResultados(await accion());
      await alTerminar();
    } catch (e) {
      setError(mensajeDeError(e));
    } finally {
      setEnCurso(null);
    }
  };

  return {
    enCurso,
    origen,
    resultados,
    error,
    enviarATodos: () => ejecutar({ tipo: 'todos' }, () => api.enviarRecordatorioATodos()),
    enviarFactura: (facturaId) =>
      ejecutar({ tipo: 'factura', facturaId }, async () => [await api.enviarRecordatorio(facturaId)]),
    revisarVencimientos: () => ejecutar({ tipo: 'revision' }, () => api.revisarVencimientos()),
  };
}
