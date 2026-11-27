# Arquitectura

La solución es modular por capas: 4 proyectos .NET donde las referencias entre proyectos impiden que la lógica de negocio dependa de MongoDB o del correo. Encima de ellos hay una interfaz en React que consume la API por HTTP.

## Vista general

```mermaid
flowchart LR
    web["web<br/>React + TypeScript"] -->|HTTP / JSON| api

    subgraph net [Solución .NET]
        api["Recordatorios.Api<br/>Controllers, DI, errores"]
        app["Recordatorios.Application<br/>Casos de uso + interfaces"]
        dom["Recordatorios.Domain<br/>Entidades + política"]
        inf["Recordatorios.Infrastructure<br/>MongoDB, SMTP, seed"]

        api --> app
        api --> inf
        inf --> app
        app --> dom
        inf --> dom
    end

    inf -->|MongoDB.Driver| mongo[(MongoDB)]
    inf -->|MailKit / SMTP| smtp[[Servidor SMTP]]
```

Las flechas son referencias de proyecto. **Application no referencia a Infrastructure**: define las interfaces `IClienteRepository`, `IFacturaRepository` e `IEmailSender`, y es Infrastructure quien las implementa. Api es el único proyecto que conoce a todos y registra las implementaciones reales en el contenedor de dependencias.

## Responsabilidades por capa

| Proyecto | Responsabilidad | No hace |
| --- | --- | --- |
| `Recordatorios.Domain` | Entidades `Cliente` y `Factura`, constantes de estado y `PoliticaDeTransicion`. Sin paquetes externos. | Acceso a datos, HTTP, correo |
| `Recordatorios.Application` | Casos de uso (`ProcesarRecordatorios`, `ObtenerResumenFacturas`, `ListarClientes`, `CrearCliente`, `CrearFactura`), las interfaces que necesita el negocio y los errores controlados | Consultas a MongoDB, envío real de correo |
| `Recordatorios.Infrastructure` | Repositorios con MongoDB.Driver, `SmtpEmailSender` con MailKit, seed de datos y `AddInfrastructure` | Reglas de negocio |
| `Recordatorios.Api` | Controllers, middleware global de errores, respuesta uniforme, Swagger, CORS y registro de dependencias | Lógica de negocio, consultas directas |
| `web` | Tarjetas por estado, tabla con envío por factura, envío a todos con confirmación, formulario de búsqueda y alta de clientes y facturas | Reglas de transición de estado ni filtrado: la tabla muestra lo que devuelve la API al pulsar "Buscar" |

## Flujo del proceso de recordatorios

```mermaid
sequenceDiagram
    actor U as Usuario
    participant W as web (React)
    participant A as Api
    participant P as ProcesarRecordatorios
    participant R as Repositorios (MongoDB)
    participant E as IEmailSender (SMTP)

    U->>W: Pulsa "Enviar recordatorio a todos" y confirma
    W->>A: POST /api/recordatorios
    A->>P: EjecutarParaTodosAsync()
    loop por cada cliente
        P->>R: Facturas del cliente
        loop por cada factura
            P->>P: PoliticaDeTransicion.ObtenerTransicion(estado)
            alt estado con transición
                P->>E: Enviar correo con el mensaje de la transición
                alt correo enviado
                    P->>R: ActualizarEstado(id, estadoAnterior, estadoNuevo)
                else falló el envío
                    P->>P: Registrar error, la factura queda igual
                end
            else otro estado
                P->>P: Ignorar
            end
        end
    end
    P-->>A: Resultado por factura
    A-->>W: { exito, datos, error }
    W->>A: GET /api/facturas (refresca la tabla)
```

El botón **Enviar recordatorio** de cada fila sigue el mismo camino para una sola factura: `POST /api/facturas/{id}/recordatorio` llama a `ProcesarRecordatorios.EjecutarParaFacturaAsync`. Este usa la misma política y la misma regla de actualizar solo después del envío, y responde 400 si la factura no tiene un recordatorio pendiente.

## Carga de datos en la pantalla

Toda la página se alimenta con **2 endpoints, cada uno pedido una sola vez por necesidad**:

| Momento | Peticiones |
| --- | --- |
| Abrir la página | 1 `GET /api/clientes` + 1 `GET /api/facturas` |
| Buscar, enviar un recordatorio o crear una factura | 1 `GET /api/facturas` |
| Crear un cliente | 1 `GET /api/clientes` |

`GET /api/facturas` devuelve en la misma respuesta las facturas filtradas para la tabla y el **resumen global** para las tarjetas y el botón "Enviar a todos": total, conteo por estado, pendientes y clientes con pendientes. MongoDB calcula el resumen con un solo `$group`, sin descargar las facturas, y qué estados cuentan como pendientes lo decide `PoliticaDeTransicion`. El frontend no filtra ni cuenta: muestra lo que recibe.

En desarrollo, `<StrictMode>` de React monta la página dos veces a propósito. La primera carga se cancela con `AbortController`, pero puede verse en la pestaña Red. En producción no ocurre: medido con el build de producción, son exactamente 1 + 1 peticiones. Los tests de `web` verifican estos conteos.

## Estados de una factura

```mermaid
stateDiagram-v2
    [*] --> activo
    [*] --> primerrecordatorio
    primerrecordatorio --> segundorecordatorio: correo "ha pasado a segundo recordatorio"
    segundorecordatorio --> desactivado: correo "va a ser desactivada"
    activo --> activo: el proceso lo ignora
    desactivado --> [*]
```

## Modelo de datos en MongoDB

Base `recordatorios_facturas`, con 2 colecciones relacionadas por el identificador del cliente.

| Colección | Campo | Tipo | Uso |
| --- | --- | --- | --- |
| `clientes` | `_id` | ObjectId | Identificador |
| `clientes` | `nombre` | string | Nombre que aparece en el correo y en la interfaz |
| `clientes` | `email` | string | Destinatario del recordatorio (índice único) |
| `facturas` | `_id` | ObjectId | Identificador |
| `facturas` | `clienteId` | ObjectId | Cliente dueño de la factura (con índice) |
| `facturas` | `numero` | string | Número visible de la factura |
| `facturas` | `valor` | Decimal128 | Valor de la factura |
| `facturas` | `fechaEmision` | date | Fecha de emisión |
| `facturas` | `estado` | string | Estado actual |

Infrastructure usa sus propias clases de documento (`ClienteDocumento`, `FacturaDocumento`) y las convierte a entidades del dominio. Así el dominio no depende de atributos ni de tipos de MongoDB.

## Decisiones

| Decisión | Motivo |
| --- | --- |
| **La regla de transición es una tabla en el dominio** (`PoliticaDeTransicion`) | Agregar un tercer recordatorio es añadir una fila, sin modificar el caso de uso (principio abierto/cerrado) |
| **El estado se actualiza solo después de enviar el correo** | Si el correo falla, la factura queda como estaba y el error vuelve en el resultado, así el cliente nunca salta un aviso |
| **La actualización filtra por id y por estado anterior** | Si el proceso corre 2 veces al mismo tiempo, la segunda actualización no encuentra la factura en el estado esperado y no la avanza otro paso |
| **Un correo por factura** | Es el supuesto del plan. El correo consolidado por cliente queda como paso a seguir |
| **Los estados se guardan tal como los escribe el enunciado** | `primerrecordatorio`, `segundorecordatorio`, `desactivado`, más `activo` para demostrar que el proceso ignora las demás facturas |
| **3 interfaces pequeñas en lugar de un servicio grande** | Segregación de interfaces: cada caso de uso recibe solo lo que necesita |
| **Errores controlados como excepciones de Application** | El middleware las traduce a 404 o 400 con la respuesta uniforme, y los controllers no tienen try/catch |
| **Secretos fuera del repositorio** | `user-secrets` en local y variables de entorno en el servidor. `appsettings.json` solo tiene valores por defecto |
| **CORS y URL de la API configurables** | El frontend puede desplegarse en Vercel y la API en otro servidor sin recompilar |
| **Alta de clientes y facturas desde la interfaz** | Cambio de alcance respecto al plan original, para que quien evalúa pruebe el proceso con su propio correo |
| **Fuera del alcance: autenticación, colas, caché, tareas programadas y Docker** | El enunciado no los pide. Se listan como pasos a seguir |

## SOLID

| Principio | Dónde se ve |
| --- | --- |
| Responsabilidad única | El controller enruta, el caso de uso orquesta, el repositorio persiste, `SmtpEmailSender` envía y `PoliticaDeTransicion` decide |
| Abierto/cerrado | Un estado nuevo se agrega como fila en la política, sin tocar `ProcesarRecordatorios` |
| Sustitución de Liskov | Los repositorios y el `IEmailSender` falsos de los tests reemplazan a los reales sin cambiar el caso de uso |
| Segregación de interfaces | `IClienteRepository`, `IFacturaRepository` e `IEmailSender` son pequeñas y separadas |
| Inversión de dependencias | Application define las interfaces e Infrastructure las implementa; Api las conecta en el contenedor de .NET |

## Inyección de dependencias

- **Backend:** `AddInfrastructure` registra MongoDB, los repositorios, el envío SMTP y el seed. `Program.cs` registra los casos de uso, y los controllers los reciben con `[FromServices]`.
- **Frontend:** la interfaz `FacturasApi` define lo que la pantalla necesita del backend. `HttpFacturasApi` la implementa con `fetch` y `FacturasApiProvider` (React Context) la entrega a los componentes. En los tests se inyecta `FakeFacturasApi`.

## Pruebas

| Proyecto | Qué cubre |
| --- | --- |
| `Recordatorios.Domain.Tests` (xUnit) | Transiciones de la política y estados que no generan acción |
| `Recordatorios.Application.Tests` (xUnit, dependencias falsas escritas a mano) | Avance de cada estado con 1 correo, estados ignorados, fallo de correo sin cambio de estado, cliente sin pendientes, cliente inexistente, doble ejecución, 3 clientes, envío de una sola factura, resumen con filtros, validaciones de alta, formato del correo independiente de la cultura del servidor |
| `web` (Vitest + React Testing Library) | Tabla con las facturas, filtro por estado, envío a todos con confirmación (y cancelación), envío de una sola factura, botón solo en facturas pendientes, error de la API visible, alta de cliente y factura |
