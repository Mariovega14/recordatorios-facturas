# Prueba técnica: recordatorios de facturas

**Resultado final, progreso y pasos a seguir**

Repositorio: `<ENLACE AL REPOSITORIO EN GITHUB>`

## 1. Resultado final

Se construyó una API en ASP.NET Core 8 con C#. Lee las facturas de MongoDB, envía un correo al cliente según el estado de cada factura y actualiza ese estado solo después de confirmar el envío. La acompaña una interfaz en React con TypeScript que muestra el resumen de todas las facturas y permite ejecutar el proceso.

### Requisitos funcionales

| N.º | Requisito | Estado | Cómo se comprobó |
| --- | --- | --- | --- |
| 1 | Conectarse con una base de datos creada en MongoDB | ✅ | La API arranca contra MongoDB Atlas y el seed crea las 2 colecciones |
| 2 | Extraer los datos de las facturas de un cliente | ✅ | `GET /api/facturas?clienteId=...` y `IFacturaRepository.ObtenerPorClienteAsync` |
| 3 | Revisar que el estado esté en "primerrecordatorio" o "segundorecordatorio" | ✅ | `PoliticaDeTransicion` y tests de dominio y de caso de uso |
| 4 | Enviar un email al cliente informando según el estado encontrado | ✅ | Correos recibidos en Gmail con el texto de cada caso |
| 5 | Una vez enviado el correo, actualizar el estado | ✅ | Test de fallo de correo sin cambio de estado, y consulta en MongoDB después de ejecutar |
| 6 | Que el proceso funcione con 3 clientes diferentes | ✅ | `POST /api/recordatorios` devolvió resultados de los 3 clientes del seed |
| 7 | Ver un resumen de todas las facturas en una interfaz gráfica | ✅ | Pantalla React con tarjetas por estado, tabla y filtros |

### Ejecución real del proceso

Resultado de `POST /api/recordatorios` sobre los datos del seed:

| Factura | Cliente | Antes | Después | Correo |
| --- | --- | --- | --- | --- |
| FAC-1001 | Comercial Andina S.A.S. | primerrecordatorio | segundorecordatorio | Enviado |
| FAC-1002 | Comercial Andina S.A.S. | activo | activo | No aplica |
| FAC-2001 | Distribuidora del Valle Ltda. | segundorecordatorio | desactivado | Enviado |
| FAC-2002 | Distribuidora del Valle Ltda. | desactivado | desactivado | No aplica |
| FAC-3001 | Tecnología Caribe S.A. | primerrecordatorio | segundorecordatorio | Enviado |
| FAC-3002 | Tecnología Caribe S.A. | segundorecordatorio | desactivado | Enviado |

### Capturas

**Interfaz: resumen de facturas**

![Interfaz con el resumen de facturas](capturas/interfaz.png)

**Interfaz: resultado del proceso**

![Resultado del proceso en la interfaz](capturas/resultado-proceso.png)

**Correos recibidos**

![Correos de recordatorio en la bandeja](capturas/correos.png)

**Tests pasando**

![Tests del backend y del frontend pasando](capturas/tests.png)

### Pruebas automatizadas

| Proyecto | Tests | Resultado |
| --- | --- | --- |
| Recordatorios.Domain.Tests (xUnit) | 7 | ✅ Todos pasan |
| Recordatorios.Application.Tests (xUnit) | 34 | ✅ Todos pasan |
| web (Vitest + React Testing Library) | 12 | ✅ Todos pasan |
| **Total** | **53** | |

### Criterios de evaluación

| Criterio | Evidencia |
| --- | --- |
| Clean Code y SOLID | Clases pequeñas con una responsabilidad y nombres del negocio. La regla de transición es una tabla extensible sin tocar el caso de uso, hay 3 interfaces pequeñas y las capas dependen de abstracciones. Detalle en [ARCHITECTURE.md](../ARCHITECTURE.md#solid) |
| Unit Test | 53 tests en el dominio, los casos de uso y la interfaz, sin depender de MongoDB ni de SMTP reales. Incluyen tests que verifican cuántas peticiones hace la pantalla en cada acción |
| Documentación, planteamiento y arquitectura | [README.md](../README.md), [ARCHITECTURE.md](../ARCHITECTURE.md) con diagramas y decisiones, y este documento |
| Inyección de dependencias | Interfaces en Application, implementaciones registradas desde Api con `AddInfrastructure`, y React Context para entregar `FacturasApi` en el frontend |
| FrontEnd en Angular, React o Flutter | React 19 con TypeScript y Vite |

### Supuestos

- Se envía un correo por factura y no uno consolidado por cliente.
- El estado se actualiza solo después de que el correo se envió correctamente.
- Las facturas en cualquier otro estado no se tocan.
- Los estados se guardan exactamente como los escribe el enunciado: "primerrecordatorio", "segundorecordatorio" y "desactivado".

## 2. Progreso

El trabajo se hizo en 7 fases, de la 0 a la 6, cada una con un criterio de terminado comprobado antes de pasar a la siguiente.

| Fase | Qué se hizo | Resultado |
| --- | --- | --- |
| 0. Base de la solución | `Recordatorios.sln` con 4 proyectos en `src`, 2 de tests y la carpeta `web`, con las referencias entre capas y el `.gitignore` | Compila con 0 errores y 0 advertencias |
| 1. Domain | Entidades, estados y política de transición como tabla | 7 tests, sin paquetes externos |
| 2. Application | Interfaces, `ProcesarRecordatorios`, `RedactorDeCorreo`, `ObtenerResumenFacturas`, `ListarClientes`, `CrearCliente` y `CrearFactura` | 34 tests con dependencias falsas |
| 3. Infrastructure | Repositorios MongoDB, envío SMTP con MailKit (HTML y texto, UTF-8), seed de 3 clientes y `AddInfrastructure` | Conectado a Atlas, seed creado y correo de prueba recibido |
| 4. Api | 7 endpoints, middleware de errores, respuesta uniforme, Swagger y CORS configurable | Proceso completo ejecutado: correos enviados y estados cambiados en MongoDB |
| 5. Frontend | Tarjetas por estado, tabla con botón de envío por factura, envío a todos con confirmación, búsqueda filtrada por la API, alta de cliente y factura, y `FacturasApi` inyectada por Context | 12 tests, build y lint sin advertencias |
| 6. Documentación | README, ARCHITECTURE.md y este documento | |

### Cambio respecto al plan inicial

Se agregaron `POST /api/clientes` y `POST /api/clientes/{id}/facturas`, con sus formularios en la interfaz. Así quien evalúa puede crear un cliente con su propio correo, agregarle facturas y recibir los recordatorios en su bandeja, sin depender de los correos del seed. Los casos de uso validan el formato del correo, que no esté repetido, el número de la factura, que el valor sea positivo y que el estado sea uno de los 4 conocidos.

También se agregó `POST /api/facturas/{id}/recordatorio` y, en la tabla, un botón **Enviar recordatorio** en cada factura pendiente. Así se puede enviar el recordatorio de una sola factura sin escribir a los demás clientes. El envío a todos los clientes, que es el que pide el enunciado, sigue disponible con el botón **Enviar recordatorio a todos**, que pide confirmación antes de enviar.

## 3. Pasos a seguir

| Mejora | Descripción |
| --- | --- |
| Ejecución programada | Correr el proceso automáticamente, por ejemplo cada día, con un `BackgroundService` o Hangfire, en lugar de depender de un botón |
| Autenticación y roles | Proteger los endpoints, sobre todo los que envían correos y crean datos, con JWT o Azure AD |
| Reintentos de correo | Reintentar los envíos fallidos con espera exponencial (Polly) y guardar el historial de intentos |
| Correo consolidado por cliente | Un solo correo con todas las facturas pendientes del cliente, para no saturar su bandeja |
| Plantillas HTML | Correos con formato HTML y la marca de la empresa |
| Límite de uso | Limitar cuántos clientes y correos se pueden crear desde la interfaz pública, para evitar abusos del servidor SMTP |
| Despliegue | Frontend en Vercel y API en un servidor .NET con variables de entorno (ver README). Agregar Docker y CI con GitHub Actions para compilar y correr los tests en cada push |
| Tests de integración | Probar los repositorios contra un MongoDB real con Testcontainers, y la API con `WebApplicationFactory` |
