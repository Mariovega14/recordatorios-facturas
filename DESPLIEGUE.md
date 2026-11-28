# Despliegue

La versión desplegada:

- Aplicación: https://recordatorios-facturas.vercel.app
- API (Swagger): https://recordatorios-facturas-e0d6bcd9e4f6fwgd.westus3-01.azurewebsites.net/swagger

Para desplegar una copia propia se necesitan cuentas en MongoDB Atlas, Azure, Vercel y GitHub, y un correo de Gmail con verificación en dos pasos.

## 1. Base de datos (MongoDB Atlas)

1. Crear un cluster gratis (M0).
2. **Database Access:** crear un usuario con contraseña.
3. **Network Access:** agregar `0.0.0.0/0`, porque Azure no tiene una IP fija en el plan gratis.
4. Copiar la cadena de conexión (`mongodb+srv://usuario:contraseña@...`).

No hace falta crear colecciones. Al arrancar, la API crea los índices y, si la base está vacía, 3 clientes con facturas de prueba.

## 2. Correo (Gmail)

En la cuenta de Google: **Seguridad → Contraseñas de aplicaciones**, y crear una. Esa contraseña de 16 letras es `Smtp__Password`.

## 3. API (Azure App Service)

1. Crear una **Aplicación web**:
   - Publicar: **Código**
   - Pila: **.NET 10 (LTS)**
   - Sistema operativo: **Linux**
   - Plan: **Gratis F1**
2. **Configuración → Variables de entorno:**

   | Nombre | Valor |
   | --- | --- |
   | `MongoDb__ConnectionString` | cadena de Atlas |
   | `Smtp__Usuario` | correo de Gmail |
   | `Smtp__Password` | contraseña de aplicación |
   | `Smtp__RemitenteEmail` | correo de Gmail |
   | `Cors__AllowedOrigins__0` | URL de Vercel (paso 5) |

3. **Configuración → Configuración general:** activar *SCM Basic Auth Publishing Credentials*.
4. **Información general → Descargar perfil de publicación.**

## 4. GitHub Actions

En el repositorio, **Settings → Secrets and variables → Actions** (a nivel de repositorio, no de entorno):

| Tipo | Nombre | Valor |
| --- | --- | --- |
| Secret | `AZURE_WEBAPP_PUBLISH_PROFILE` | contenido del perfil de publicación |
| Variable | `AZURE_WEBAPP_NAME` | nombre de la Web App |
| Variable | `API_URL` | `https://<dominio>.azurewebsites.net`, sin `/` al final |

Luego **Actions → Desplegar API → Run workflow** (o un push a `main`). El workflow corre los tests, publica y despliega.

`Revisión diaria de vencimientos` corre solo todos los días a las 8:00 a. m. (hora Colombia) y también se puede lanzar a mano.

## 5. Frontend (Vercel)

1. **Add New → Project** e importar el repositorio.
2. **Root Directory:** `web`. Framework: Vite.
3. **Environment Variables:** `VITE_API_URL` = URL de la API, sin `/` al final.
4. **Deploy.**
5. Poner la URL de Vercel en `Cors__AllowedOrigins__0` en Azure y reiniciar la app.

Si se cambia `VITE_API_URL` después, hay que hacer **Redeploy**, porque la variable se fija al construir.

## Comprobar

1. Abrir `/swagger` de la API y ejecutar `GET /api/facturas`. La primera vez tarda unos 30 segundos mientras la app despierta.
2. Abrir la aplicación en Vercel: debe mostrar las facturas.
3. Lanzar `Revisión diaria de vencimientos` en Actions y revisar que lleguen los correos.

## Problemas comunes

| Síntoma | Causa |
| --- | --- |
| La API se cae al arrancar (503 o 500.30) | Atlas no permite la IP o la cadena de conexión está mal |
| `No credentials found` en Actions | El secreto se creó como secreto de entorno y no de repositorio |
| El frontend llama a `localhost` | Falta `VITE_API_URL` en Vercel, o no se hizo Redeploy |
| Error de CORS en el navegador | `Cors__AllowedOrigins__0` no tiene la URL exacta de Vercel |
