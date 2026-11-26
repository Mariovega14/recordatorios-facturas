import { createContext, useContext, type ReactNode } from 'react';
import type { FacturasApi } from './FacturasApi';

const FacturasApiContext = createContext<FacturasApi | null>(null);

/** Inyecta la implementación de FacturasApi a todos los componentes. */
export function FacturasApiProvider({ api, children }: { api: FacturasApi; children: ReactNode }) {
  return <FacturasApiContext.Provider value={api}>{children}</FacturasApiContext.Provider>;
}

// eslint-disable-next-line react-refresh/only-export-components
export function useFacturasApi(): FacturasApi {
  const api = useContext(FacturasApiContext);
  if (!api) {
    throw new Error('useFacturasApi debe usarse dentro de FacturasApiProvider.');
  }
  return api;
}
