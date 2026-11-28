# Recordatorios de facturas

API en .NET 10 que revisa las facturas en MongoDB, le envía un correo al cliente y actualiza el estado. Incluye una pantalla en React con el resumen de las facturas.

**Demo**

- Aplicación: https://recordatorios-facturas.vercel.app
- API (Swagger): https://recordatorios-facturas-e0d6bcd9e4f6fwgd.westus3-01.azurewebsites.net/swagger

La API está en el plan gratis de Azure y se apaga cuando no se usa, así que la primera carga puede tardar unos 30 segundos.

## Resultado

| Requisito | Dónde |
| --- | --- |
| Conexión a MongoDB y lectura de las facturas de un cliente | `Infrastructure/Persistencia`, `POST /api/clientes/{id}/recordatorios` |
| Solo procesa `primerrecordatorio` y `segundorecordatorio` | `Domain/PoliticaDeTransicion.cs` |
| Correo según el estado encontrado | `Application/CasosDeUso/RedactorDeCorreo.cs`, `Infrastructure/Email` |
| Actualiza el estado solo si el correo se envió | `Application/CasosDeUso` |
| Funciona con 3 clientes | Datos de prueba en `Infrastructure/Persistencia/SeedDatos.cs` |
| Resumen de todas las facturas en una interfaz gráfica | `web/` (React) |
| .NET y C#, solución de Visual Studio | `Recordatorios.sln` |
| Unit tests | 92 en .NET (xUnit) y 16 en React (Vitest) |
| Inyección de dependencias | `AddApplication` y `AddInfrastructure`, conectados en `Program.cs` |
| Documentación y arquitectura | Este README, [ARCHITECTURE.md](ARCHITECTURE.md) y [DESPLIEGUE.md](DESPLIEGUE.md) |

Adicional: revisión diaria automática por fecha de vencimiento, despliegue continuo en Azure y frontend en Vercel.

### Cómo revisarlo

1. Abrir la aplicación: muestra el resumen de las facturas de los clientes, con filtros por cliente y estado.
2. Enviar el recordatorio de una factura en `primerrecordatorio` o `segundorecordatorio`: el estado avanza y llega el correo.
3. En Swagger se pueden probar los mismos procesos por cliente (`POST /api/clientes/{id}/recordatorios`) o para todos (`POST /api/recordatorios`).

### Próximos pasos

- Autenticación para la pantalla y la API.
- Reintentos y registro de los correos que fallan.
- Plantillas de correo editables sin desplegar.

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
dotnet user-secrets set "Smtp:RemitenteEmail" "tucorreo@gmail.com"
```

Guía completa paso a paso, con Visual Studio y solución de problemas, en [DESPLIEGUE.md](DESPLIEGUE.md).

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

- API en Azure App Service (Linux, .NET 10). La configuración va en variables de entorno: `MongoDb__ConnectionString`, `Smtp__Usuario`, `Smtp__Password`, `Smtp__RemitenteEmail`, `Cors__AllowedOrigins__0` (la URL de Vercel).
- Despliegue con GitHub Actions (`.github/workflows/desplegar-api.yml`) en cada push a `main`; usa el secreto `AZURE_WEBAPP_PUBLISH_PROFILE` y la variable `AZURE_WEBAPP_NAME`.
- Frontend en Vercel (carpeta `web`) con `VITE_API_URL` apuntando a la API.
- La revisión diaria la ejecuta GitHub Actions (`.github/workflows/revision-diaria.yml`) con la variable `API_URL`.

Paso a paso en [DESPLIEGUE.md](DESPLIEGUE.md).
