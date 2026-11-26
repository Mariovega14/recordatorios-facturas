import { useState, type FormEvent } from 'react';
import { ESTADOS, ETIQUETAS_ESTADO, SIN_FILTROS, type Cliente, type FiltrosFacturas } from '../api/tipos';

interface Props {
  clientes: Cliente[];
  buscando: boolean;
  onBuscar: (filtros: FiltrosFacturas) => void;
}

/** Formulario de búsqueda: los filtros solo se aplican al pulsar "Buscar", y los aplica la API. */
export function Filtros({ clientes, buscando, onBuscar }: Props) {
  const [filtros, setFiltros] = useState<FiltrosFacturas>(SIN_FILTROS);

  const enviar = (e: FormEvent) => {
    e.preventDefault();
    onBuscar(filtros);
  };

  const limpiar = () => {
    setFiltros(SIN_FILTROS);
    onBuscar(SIN_FILTROS);
  };

  return (
    <form className="filtros" onSubmit={enviar} role="search" aria-label="Buscar facturas">
      <label>
        Cliente
        <select value={filtros.clienteId} onChange={(e) => setFiltros({ ...filtros, clienteId: e.target.value })}>
          <option value="">Todos los clientes</option>
          {clientes.map((c) => (
            <option key={c.id} value={c.id}>
              {c.nombre}
            </option>
          ))}
        </select>
      </label>
      <label>
        Estado
        <select value={filtros.estado} onChange={(e) => setFiltros({ ...filtros, estado: e.target.value })}>
          <option value="">Todos los estados</option>
          {ESTADOS.map((estado) => (
            <option key={estado} value={estado}>
              {ETIQUETAS_ESTADO[estado]}
            </option>
          ))}
        </select>
      </label>
      <div className="filtros__acciones">
        <button className="boton boton--primario" type="submit" disabled={buscando}>
          {buscando ? 'Buscando…' : 'Buscar'}
        </button>
        <button className="boton" type="button" onClick={limpiar} disabled={buscando}>
          Limpiar
        </button>
      </div>
    </form>
  );
}
