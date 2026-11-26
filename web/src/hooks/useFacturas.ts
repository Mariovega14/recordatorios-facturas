import { useCallback, useEffect, useRef, useState } from 'react';
import { useFacturasApi } from '../api/FacturasApiContext';
import { SIN_FILTROS, type Cliente, type Factura, type FiltrosFacturas, type ResumenGlobal } from '../api/tipos';
import { mensajeDeError } from '../errores';

export interface DatosFacturas {
  clientes: Cliente[];
  /** Facturas de la tabla, ya filtradas por la API. */
  facturas: Factura[];
  /** Conteos globales para las tarjetas y el panel de envío; no dependen de los filtros. */
  resumen: ResumenGlobal | null;
  filtrosAplicados: FiltrosFacturas;
  cargando: boolean;
  error: string | null;
  /** GET /api/facturas con nuevos filtros. */
  buscar: (filtros: FiltrosFacturas) => Promise<void>;
  /** Repite la búsqueda actual: 1 petición, solo a /api/facturas. */
  refrescarFacturas: () => Promise<void>;
  /** Solo /api/clientes, por ejemplo después de crear un cliente. */
  refrescarClientes: () => Promise<void>;
  /** Ambas, para reintentar después de un error. */
  recargarTodo: () => Promise<void>;
}

/**
 * Única fuente de datos de la página. Cada endpoint se pide una sola vez por necesidad:
 * GET /api/facturas trae la tabla y el resumen juntos, y GET /api/clientes solo se repite si cambian los clientes.
 */
export function useFacturas(): DatosFacturas {
  const api = useFacturasApi();
  const [clientes, setClientes] = useState<Cliente[]>([]);
  const [facturas, setFacturas] = useState<Factura[]>([]);
  const [resumen, setResumen] = useState<ResumenGlobal | null>(null);
  const [filtrosAplicados, setFiltrosAplicados] = useState<FiltrosFacturas>(SIN_FILTROS);
  const [cargando, setCargando] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Cada búsqueda nueva cancela la anterior que siga en curso, así nunca se pinta una respuesta vieja.
  const busquedaEnCurso = useRef<AbortController | null>(null);

  const buscar = useCallback(
    async (filtros: FiltrosFacturas) => {
      busquedaEnCurso.current?.abort();
      const controlador = new AbortController();
      busquedaEnCurso.current = controlador;

      setCargando(true);
      setError(null);
      try {
        const resultado = await api.listarFacturas(filtros, { signal: controlador.signal });
        setFacturas(resultado.facturas);
        setResumen(resultado.resumen);
        setFiltrosAplicados(filtros);
      } catch (e) {
        if (!controlador.signal.aborted) setError(mensajeDeError(e));
      } finally {
        if (!controlador.signal.aborted) setCargando(false);
      }
    },
    [api],
  );

  const refrescarClientes = useCallback(async () => {
    try {
      setClientes(await api.listarClientes());
    } catch (e) {
      setError(mensajeDeError(e));
    }
  }, [api]);

  const refrescarFacturas = useCallback(() => buscar(filtrosAplicados), [buscar, filtrosAplicados]);

  const recargarTodo = useCallback(
    async () => {
      await Promise.all([refrescarClientes(), buscar(filtrosAplicados)]);
    },
    [refrescarClientes, buscar, filtrosAplicados],
  );

  // Carga inicial: exactamente 1 GET /api/clientes y 1 GET /api/facturas.
  useEffect(() => {
    const controlador = new AbortController();

    api
      .listarClientes({ signal: controlador.signal })
      .then(setClientes)
      .catch((e) => {
        if (!controlador.signal.aborted) setError(mensajeDeError(e));
      });
    void buscar(SIN_FILTROS);

    // En desarrollo, StrictMode monta el componente dos veces: la primera carga se cancela aquí.
    return () => {
      controlador.abort();
      busquedaEnCurso.current?.abort();
    };
  }, [api, buscar]);

  return {
    clientes,
    facturas,
    resumen,
    filtrosAplicados,
    cargando,
    error,
    buscar,
    refrescarFacturas,
    refrescarClientes,
    recargarTodo,
  };
}
