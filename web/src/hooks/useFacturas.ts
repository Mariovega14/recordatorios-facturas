import { useCallback, useEffect, useRef, useState } from 'react';
import { useFacturasApi } from '../api/FacturasApiContext';
import { SIN_FILTROS, type Cliente, type Factura, type FiltrosFacturas, type ResumenGlobal } from '../api/tipos';
import { mensajeDeError } from '../errores';

export interface DatosFacturas {
  clientes: Cliente[];
  facturas: Factura[];
  resumen: ResumenGlobal | null;
  filtrosAplicados: FiltrosFacturas;
  cargando: boolean;
  error: string | null;
  buscar: (filtros: FiltrosFacturas) => Promise<void>;
  refrescarFacturas: () => Promise<void>;
  refrescarClientes: () => Promise<void>;
  // Para el botón "Reintentar".
  recargarTodo: () => Promise<void>;
}

/** Datos de la página. Al abrir hace 1 GET de clientes y 1 de facturas. */
export function useFacturas(): DatosFacturas {
  const api = useFacturasApi();
  const [clientes, setClientes] = useState<Cliente[]>([]);
  const [facturas, setFacturas] = useState<Factura[]>([]);
  const [resumen, setResumen] = useState<ResumenGlobal | null>(null);
  const [filtrosAplicados, setFiltrosAplicados] = useState<FiltrosFacturas>(SIN_FILTROS);
  const [cargando, setCargando] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Una búsqueda nueva cancela la anterior.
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

  // Carga inicial.
  useEffect(() => {
    const controlador = new AbortController();

    api
      .listarClientes({ signal: controlador.signal })
      .then(setClientes)
      .catch((e) => {
        if (!controlador.signal.aborted) setError(mensajeDeError(e));
      });
    void buscar(SIN_FILTROS);

    // StrictMode monta dos veces en desarrollo; la primera se cancela.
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
