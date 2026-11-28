# Recordatorios de facturas

API en .NET 10 que revisa las facturas en MongoDB, le envía un correo al cliente y actualiza el estado. Incluye una pantalla en React con el resumen de las facturas.

| Estado | Correo | Pasa a |
| --- | --- | --- |
| primerrecordatorio | La factura ha pasado a segundo recordatorio | segundorecordatorio |
| segundorecordatorio | La factura va a ser desactivada | desactivado |

El estado solo cambia si el correo se envió. Las facturas en otros estados no se tocan.

Además hay una revisión diaria por fecha de vencimiento: 1 día antes pasa de primer a segundo recordatorio y el día del vencimiento se desactiva.

## Estructura

```
src/
  Recordatorios.Domain          entidades y reglas de estado
  Recordatorios.Application     casos de uso e interfaces
  Recordatorios.Infrastructure  MongoDB, SMTP (MailKit), datos de prueba
  Recordatorios.Api             controllers, errores, Swagger
tests/                          xUnit para Domain, Application y Api
web/                            React + TypeScript + Vite
```

Más detalle en [ARCHITECTURE.md](ARCHITECTURE.md).

## Configuración

Los secretos van en user-secrets, no en `appsettings.json`:

```bash
cd src/Recordatorios.Api
dotnet user-secrets set "MongoDb:ConnectionString" "mongodb+srv://..."
dotnet user-secrets set "Smtp:Usuario" "tucorreo@gmail.com"
dotnet user-secrets set "Smtp:Password" "contraseña de aplicación de Gmail"
```

Opcional, para que los correos de los 3 clientes de prueba lleguen a tu bandeja (antes del primer arranque):

```bash
dotnet user-secrets set "Seed:Correos:0" "tucorreo+1@gmail.com"
dotnet user-secrets set "Seed:Correos:1" "tucorreo+2@gmail.com"
dotnet user-secrets set "Seed:Correos:2" "tucorreo+3@gmail.com"
```

## Ejecutar

```bash
dotnet run --project src/Recordatorios.Api --launch-profile http
```

API en http://localhost:5021 y Swagger en http://localhost:5021/swagger. Si la base está vacía se crean 3 clientes con facturas.

```bash
cd web
npm install
npm run dev
```

Pantalla en http://localhost:5173. Para usar otra API, define `VITE_API_URL` en `web/.env.local`.

## Endpoints

| Método | Ruta | |
| --- | --- | --- |
| GET | /api/clientes | Clientes |
| POST | /api/clientes | Crear cliente |
| POST | /api/clientes/{id}/facturas | Crear factura |
| POST | /api/clientes/{id}/recordatorios | Recordatorios de un cliente |
| GET | /api/facturas?clienteId=&estado= | Facturas filtradas y resumen |
| POST | /api/facturas/{id}/recordatorio | Recordatorio de una factura |
| POST | /api/recordatorios | Recordatorios de todos los clientes |
| POST | /api/vencimientos/revisar | Revisión diaria (para un cron) |

Todas responden `{ "exito", "datos", "error" }`. Errores: 400 datos inválidos, 404 no existe, 409 regla de negocio.

## Tests

```bash
dotnet test
cd web && npm test
```

## Producción

- API en Azure App Service (Linux, .NET 10). La configuración va en variables de entorno: `MongoDb__ConnectionString`, `Smtp__Usuario`, `Smtp__Password`, `Cors__AllowedOrigins__0`.
- Frontend en Vercel (carpeta `web`) con `VITE_API_URL` apuntando a la API.
- La revisión diaria la ejecuta GitHub Actions (`.github/workflows/revision-diaria.yml`) con la variable `API_URL`.
