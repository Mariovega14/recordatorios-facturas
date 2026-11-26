import { useState } from 'react';
import { useFacturasApi } from '../api/FacturasApiContext';
import type { ResultadoCliente } from '../api/tipos';
import { mensajeDeError } from '../errores';

/** Qué se está enviando en este momento: todas las facturas, una en concreto o nada. */
export type EnvioEnCurso = { tipo: 'todos' } | { tipo: 'factura'; facturaId: string } | null;

export interface EnvioRecordatorios {
  enCurso: EnvioEnCurso;
  resultados: ResultadoCliente[] | null;
  error: string | null;
  enviarATodos: () => Promise<void>;
  enviarFactura: (facturaId: string) => Promise<void>;
}

/** Envía recordatorios (a todos o a una factura) y refresca los datos al terminar. */
export function useEnvioRecordatorios(alTerminar: () => Promise<void> | void): EnvioRecordatorios {
  const api = useFacturasApi();
  const [enCurso, setEnCurso] = useState<EnvioEnCurso>(null);
  const [resultados, setResultados] = useState<ResultadoCliente[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  const ejecutar = async (envio: NonNullable<EnvioEnCurso>, accion: () => Promise<ResultadoCliente[]>) => {
    setEnCurso(envio);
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
    resultados,
    error,
    enviarATodos: () => ejecutar({ tipo: 'todos' }, () => api.enviarRecordatorioATodos()),
    enviarFactura: (facturaId) =>
      ejecutar({ tipo: 'factura', facturaId }, async () => [await api.enviarRecordatorio(facturaId)]),
  };
}
