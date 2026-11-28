# Despliegue

Pasos para correr el proyecto en un equipo local. Al final hay una sección para desplegarlo en la nube.

Si solo se quiere ver funcionando, está desplegado en:

- Aplicación: https://recordatorios-facturas.vercel.app
- API (Swagger): https://recordatorios-facturas-e0d6bcd9e4f6fwgd.westus3-01.azurewebsites.net/swagger

## Requisitos

| Herramienta | Versión |
| --- | --- |
| SDK de .NET | 10 |
| Visual Studio | 2026, con la carga de trabajo *Desarrollo de ASP.NET y web* (opcional: también funciona desde la terminal) |
| Node.js | 20 o superior |
| MongoDB | local en `localhost:27017`, o un cluster gratis de MongoDB Atlas |
| Cuenta de Gmail | con verificación en dos pasos, para enviar los correos |

## 1. Clonar

```bash
git clone https://github.com/Mariovega14/recordatorios-facturas.git
cd recordatorios-facturas
```

## 2. Base de datos

- **MongoDB local:** no hay que configurar nada. La API usa `mongodb://localhost:27017` por defecto.
- **MongoDB Atlas:** crear un usuario en *Database Access*, permitir la IP en *Network Access* y copiar la cadena de conexión. Se configura en el paso 3.

No hace falta crear colecciones. La primera vez que arranca, la API crea los índices y, si la base está vacía, 3 clientes con facturas de prueba en distintos estados.

## 3. Configurar la API

Los datos sensibles van en *user-secrets*, no en `appsettings.json`.

Para enviar correos se necesita una **contraseña de aplicación de Gmail**: cuenta de Google → *Seguridad* → *Contraseñas de aplicaciones* → crear una (16 letras).

```bash
cd src/Recordatorios.Api
dotnet user-secrets set "Smtp:Usuario" "tucorreo@gmail.com"
dotnet user-secrets set "Smtp:Password" "contraseña de aplicación"
dotnet user-secrets set "Smtp:RemitenteEmail" "tucorreo@gmail.com"

# Solo si se usa Atlas:
dotnet user-secrets set "MongoDb:ConnectionString" "mongodb+srv://usuario:contraseña@cluster.mongodb.net/"
```

Los clientes de prueba tienen correos `@example.com`. Para recibir los avisos en una bandeja real, configurar esto **antes del primer arranque**, con una base vacía:

```bash
dotnet user-secrets set "Seed:Correos:0" "tucorreo+1@gmail.com"
dotnet user-secrets set "Seed:Correos:1" "tucorreo+2@gmail.com"
dotnet user-secrets set "Seed:Correos:2" "tucorreo+3@gmail.com"
```

Con Gmail, `tucorreo+1@gmail.com` llega a `tucorreo@gmail.com`, así que se pueden simular los 3 clientes con una sola cuenta.

En Visual Studio también se puede hacer con clic derecho en `Recordatorios.Api` → **Administrar secretos de usuario**:

```json
{
  "Smtp:Usuario": "tucorreo@gmail.com",
  "Smtp:Password": "contraseña de aplicación",
  "Smtp:RemitenteEmail": "tucorreo@gmail.com",
  "Seed:Correos:0": "tucorreo+1@gmail.com",
  "Seed:Correos:1": "tucorreo+2@gmail.com",
  "Seed:Correos:2": "tucorreo+3@gmail.com"
}
```

## 4. Ejecutar la API

**Visual Studio:** abrir `Recordatorios.sln`, elegir `Recordatorios.Api` como proyecto de inicio, elegir el perfil **http** y pulsar F5.

**Terminal**, desde la raíz del repositorio:

```bash
dotnet run --project src/Recordatorios.Api --launch-profile http
```

La API queda en http://localhost:5021 y Swagger en http://localhost:5021/swagger.

## 5. Ejecutar el frontend

En otra terminal:

```bash
cd web
npm install
npm run dev
```

La pantalla queda en http://localhost:5173 y ya apunta a `http://localhost:5021`. Para usar otra API, crear `web/.env.local` con `VITE_API_URL=<url>`.

## 6. Probar

1. En la pantalla se ve el resumen de las facturas de los 3 clientes, con filtros por cliente y estado.
2. **Enviar recordatorio** en una factura en `primerrecordatorio`: llega el correo "La factura ha pasado a segundo recordatorio" y el estado pasa a `segundorecordatorio`.
3. Repetirlo: llega "La factura va a ser desactivada" y el estado pasa a `desactivado`.
4. **Enviar recordatorio a todos** procesa todas las facturas pendientes de los 3 clientes.

En Swagger están los mismos procesos: por cliente (`POST /api/clientes/{id}/recordatorios`), por factura y para todos (`POST /api/recordatorios`).

Si el correo no se puede enviar, la factura no cambia de estado y la respuesta muestra el error.

## 7. Tests

```bash
dotnet test
cd web && npm test
```

En Visual Studio: **Prueba → Ejecutar todas las pruebas**. No necesitan MongoDB ni correo.

## Problemas comunes

| Síntoma | Causa |
| --- | --- |
| La API se cierra al arrancar con un timeout de MongoDB | MongoDB local no está corriendo, o con Atlas la IP no está permitida |
| `Authentication failed` al enviar el correo | Se usó la contraseña normal de Gmail en vez de una contraseña de aplicación |
| La pantalla no carga datos | La API no está corriendo en el puerto 5021 |
| Los correos van a `@example.com` | La base ya tenía datos cuando se configuró `Seed:Correos`; vaciar la base y volver a arrancar |

---

## Despliegue en la nube (opcional)

Así está desplegada la versión de los links de arriba:

| Pieza | Servicio | Configuración |
| --- | --- | --- |
| Base de datos | MongoDB Atlas (M0) | *Network Access* con `0.0.0.0/0` |
| API | Azure App Service, **Linux**, .NET 10, plan F1 | Variables `MongoDb__ConnectionString`, `Smtp__Usuario`, `Smtp__Password`, `Smtp__RemitenteEmail`, `Cors__AllowedOrigins__0` (URL de Vercel) |
| Despliegue de la API | GitHub Actions (`desplegar-api.yml`) en cada push a `main` | Secreto `AZURE_WEBAPP_PUBLISH_PROFILE` y variable `AZURE_WEBAPP_NAME` |
| Revisión diaria | GitHub Actions (`revision-diaria.yml`), 8:00 a. m. hora Colombia | Variable `API_URL` |
| Frontend | Vercel, carpeta `web` | Variable `VITE_API_URL` con la URL de la API |
