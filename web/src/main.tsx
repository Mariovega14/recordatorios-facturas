import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { FacturasApiProvider } from './api/FacturasApiContext';
import { HttpFacturasApi } from './api/HttpFacturasApi';
import App from './App';
import './index.css';

// La URL de la API se define en VITE_API_URL (en Vercel, como variable de entorno del proyecto).
const api = new HttpFacturasApi(import.meta.env.VITE_API_URL ?? 'http://localhost:5021');

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <FacturasApiProvider api={api}>
      <App />
    </FacturasApiProvider>
  </StrictMode>,
);
