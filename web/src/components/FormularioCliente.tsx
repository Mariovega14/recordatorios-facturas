import { useState, type FormEvent } from 'react';
import { useFacturasApi } from '../api/FacturasApiContext';
import type { Cliente } from '../api/tipos';
import { mensajeDeError } from '../errores';

/** Permite que quien prueba se registre con su propio correo para recibir los recordatorios. */
export function FormularioCliente({ onCreado }: { onCreado: (cliente: Cliente) => Promise<void> | void }) {
  const api = useFacturasApi();
  const [nombre, setNombre] = useState('');
  const [email, setEmail] = useState('');
  const [enviando, setEnviando] = useState(false);
  const [mensaje, setMensaje] = useState<{ tipo: 'exito' | 'error'; texto: string } | null>(null);

  const enviar = async (e: FormEvent) => {
    e.preventDefault();
    setEnviando(true);
    setMensaje(null);
    try {
      const cliente = await api.crearCliente({ nombre, email });
      setNombre('');
      setEmail('');
      setMensaje({ tipo: 'exito', texto: `Cliente ${cliente.nombre} creado. Ahora créale una factura.` });
      await onCreado(cliente);
    } catch (error) {
      setMensaje({ tipo: 'error', texto: mensajeDeError(error) });
    } finally {
      setEnviando(false);
    }
  };

  return (
    <form className="formulario" onSubmit={enviar} aria-labelledby="titulo-cliente">
      <h3 id="titulo-cliente">1. Crea tu cliente</h3>
      <label>
        Nombre
        <input value={nombre} onChange={(e) => setNombre(e.target.value)} required maxLength={100} />
      </label>
      <label>
        Correo
        <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} required maxLength={150} />
      </label>
      <button className="boton" type="submit" disabled={enviando}>
        {enviando ? 'Creando…' : 'Crear cliente'}
      </button>
      {mensaje && (
        <p role={mensaje.tipo === 'error' ? 'alert' : 'status'} className={`alerta alerta--${mensaje.tipo}`}>
          {mensaje.texto}
        </p>
      )}
    </form>
  );
}
