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
