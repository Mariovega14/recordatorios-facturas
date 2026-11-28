# Arquitectura

```mermaid
flowchart LR
    web[React] --> api[Api]
    api --> app[Application]
    app --> dom[Domain]
    infra[Infrastructure] --> app
    infra --> mongo[(MongoDB)]
    infra --> smtp[Gmail SMTP]
```

## Capas

| Proyecto | Qué tiene |
| --- | --- |
| Domain | `Factura`, `Cliente`, estados y la política de transición |
| Application | Casos de uso e interfaces (`IFacturaRepository`, `IEmailSender`, `IReloj`) |
| Infrastructure | MongoDB, envío de correo con MailKit, datos de prueba |
| Api | Controllers, manejo de errores, Swagger |
| web | Pantalla en React que consume la API |

Application no conoce MongoDB ni el correo, solo las interfaces. Infrastructure las implementa y `Program.cs` las conecta por inyección de dependencias.

## Cómo se envía un recordatorio

1. La API recibe la petición (botón de la pantalla o la revisión diaria).
2. La política dice a qué estado pasa la factura.
3. Se envía el correo.
4. Si salió bien, la factura cambia de estado y se guarda. Si falló, queda igual.

## Decisiones

- La política es una tabla: agregar un paso es agregar una fila.
- Al guardar se filtra por el estado anterior, para no avanzar dos veces la misma factura.
- Máximo un aviso por factura al día.
- Los secretos van en user-secrets o variables de entorno.
- Los tests usan dependencias falsas, no necesitan MongoDB ni correo.

## Despliegue

```mermaid
flowchart LR
    usuario[Navegador] --> vercel[Vercel: React]
    vercel --> azure[Azure App Service: API]
    gha[GitHub Actions] -- push a main: tests y despliegue --> azure
    gha -- 8:00 a. m. diario --> azure
    azure --> atlas[(MongoDB Atlas)]
    azure --> gmail[Gmail SMTP]
```

- **API en Azure App Service (Linux, .NET 10, plan gratis).** Primero se probó en Windows, pero ahí la conexión TLS con Atlas fallaba (`The Local Security Authority cannot be contacted`). En Linux no pasa.
- **Frontend en Vercel.** Es un sitio estático; Vercel lo construye desde la carpeta `web` y la URL de la API entra en el build con `VITE_API_URL`.
- **La revisión diaria la dispara GitHub Actions y no un proceso dentro de la API.** El plan gratis de Azure apaga la app cuando no tiene tráfico, así que un temporizador interno no sería confiable. El workflow llama a `POST /api/vencimientos/revisar` y reintenta mientras la app despierta.
- **Despliegue continuo.** Cada push a `main` corre todos los tests y, si pasan, publica la API.
- **.NET 10 (LTS)**, porque .NET 8 ya no tiene soporte.

Los pasos para desplegarlo están en [DESPLIEGUE.md](DESPLIEGUE.md).
