/// <reference types="vite/client" />

interface ImportMetaEnv {
  // Ej: https://mi-servidor.com
  readonly VITE_API_URL?: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
