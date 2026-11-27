import { useEffect, useState, type FormEvent } from 'react';
import { useFacturasApi } from '../api/FacturasApiContext';
import { ESTADOS, ETIQUETAS_ESTADO, type Cliente, type EstadoFactura } from '../api/tipos';
import { mensajeDeError } from '../errores';

interface Props {
  clientes: Cliente[];
  clienteInicialId: string;
  onCreada: () => Promise<void> | void;
}

/** Fecha local en formato AAAA-MM-DD, dentro de <dias> días. */
function fechaDentroDe(dias: number): string {
  const fecha = new Date();
  fecha.setDate(fecha.getDate() + dias);
  const dosDigitos = (n: number) => String(n).padStart(2, '0');
  return `${fecha.getFullYear()}-${dosDigitos(fecha.getMonth() + 1)}-${dosDigitos(fecha.getDate())}`;
}

export function FormularioFactura({ clientes, clienteInicialId, onCreada }: Props) {
  const api = useFacturasApi();
  const [clienteId, setClienteId] = useState(clienteInicialId);
  const [numero, setNumero] = useState('');
  const [valor, setValor] = useState('');
  const [fechaVencimiento, setFechaVencimiento] = useState(() => fechaDentroDe(7));
  const [estado, setEstado] = useState<EstadoFactura>('primerrecordatorio');
  const [enviando, setEnviando] = useState(false);
  const [mensaje, setMensaje] = useState<{ tipo: 'exito' | 'error'; texto: string } | null>(null);

  useEffect(() => {
    if (clienteInicialId) setClienteId(clienteInicialId);
  }, [clienteInicialId]);

  const enviar = async (e: FormEvent) => {
    e.preventDefault();
    setEnviando(true);
    setMensaje(null);
    try {
      const factura = await api.crearFactura(clienteId, { numero, valor: Number(valor), fechaVencimiento, estado });
      setNumero('');
      setValor('');
      setMensaje({
        tipo: 'exito',
        texto: `Factura ${factura.numero} creada. Los avisos llegarán solos según su vencimiento, o envíalos desde la tabla.`,
      });
      await onCreada();
    } catch (error) {
      setMensaje({ tipo: 'error', texto: mensajeDeError(error) });
    } finally {
      setEnviando(false);
    }
  };

  return (
    <form className="formulario" onSubmit={enviar} aria-labelledby="titulo-factura">
      <h3 id="titulo-factura">2. Crea una factura</h3>
      <label>
        Cliente
        <select value={clienteId} onChange={(e) => setClienteId(e.target.value)} required>
          <option value="">Selecciona un cliente</option>
          {clientes.map((c) => (
            <option key={c.id} value={c.id}>
              {c.nombre}
            </option>
          ))}
        </select>
      </label>
      <label>
        Número
        <input value={numero} onChange={(e) => setNumero(e.target.value)} required maxLength={30} placeholder="FAC-9001" />
      </label>
      <label>
        Valor
        <input type="number" min="1" step="1" value={valor} onChange={(e) => setValor(e.target.value)} required />
      </label>
      <label>
        Fecha de vencimiento
        <input type="date" value={fechaVencimiento} onChange={(e) => setFechaVencimiento(e.target.value)} required />
      </label>
      <label>
        Estado
        <select value={estado} onChange={(e) => setEstado(e.target.value as EstadoFactura)}>
          {ESTADOS.map((e) => (
            <option key={e} value={e}>
              {ETIQUETAS_ESTADO[e]}
            </option>
          ))}
        </select>
      </label>
      <button className="boton" type="submit" disabled={enviando}>
        {enviando ? 'Creando…' : 'Crear factura'}
      </button>
      {mensaje && (
        <p role={mensaje.tipo === 'error' ? 'alert' : 'status'} className={`alerta alerta--${mensaje.tipo}`}>
          {mensaje.texto}
        </p>
      )}
    </form>
  );
}
