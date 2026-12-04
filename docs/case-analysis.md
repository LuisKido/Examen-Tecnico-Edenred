# Caso de Análisis — Módulo de Gestión de Incidencias (Logística)

Escenario: módulo de incidencias para entregas fallidas, integrado con sistemas
existentes (portal legado en Java, solo lectura), con auditoría, picos de
**10.000 incidencias/día**, API para web y terceros, *secure-by-default*, Scrum con
releases quincenales.

---

## A) Requerimientos

### Funcionales (RF)
1. **RF-01 Registrar incidencia:** un operador registra una incidencia cuando una entrega falla (número de envío, motivo tipificado, descripción y evidencia opcional).
2. **RF-02 Asignar y cambiar estado:** un supervisor asigna un responsable y cambia el estado según el ciclo de vida definido en [B.2](#b2-ciclo-de-vida-de-una-incidencia).
3. **RF-03 Historial de cambios:** cada alta, asignación y cambio de estado queda registrado (quién, qué, cuándo, valor anterior y nuevo) y se puede consultar por incidencia.
4. **RF-04 Consultar incidencias:** listado con filtros (estado, responsable, motivo, fecha, zona), búsqueda y paginación, para el front web y para terceros.
5. **RF-05 Datos del envío desde el legado:** al registrar o ver una incidencia se consultan, en solo lectura, los datos del envío en el portal Java.

### No funcionales (RNF)
1. **RNF-01 Escala:** absorber 10.000 incidencias/día con sus picos ([B.6](#b6-capacidad-10000-incidenciasdía)), con p95 < 500 ms en lecturas y < 1 s en escrituras.
2. **RNF-02 Secure-by-default:** autenticación obligatoria (OIDC/JWT), autorización por rol y *scope* ([B.3](#b3-autorización-por-rol)), validación de toda entrada, HTTPS y secretos fuera del código. Lo que no está permitido explícitamente se niega.
3. **RNF-03 Auditoría inmutable:** historial *append-only*, escrito en la misma transacción que el cambio, sin `UPDATE`/`DELETE` posibles; retención configurable.
4. **RNF-04 Observabilidad y disponibilidad:** logs estructurados, métricas y trazas con `correlationId`; objetivo 99,5 %; si el legado no responde, se puede seguir registrando incidencias.
5. **RNF-05 Contrato de API estable:** API versionada (`/v1`) y documentada con OpenAPI; los cambios para terceros no rompen el contrato.

### Supuestos
- **S-1** El portal Java expone los datos de envío por API (REST o SOAP); si no, se accede en solo lectura a su base (vistas o réplica).
- **S-2** Existe un IdP corporativo (Entra ID, Keycloak u otro) donde ya están operadores y supervisores, y los roles se gestionan ahí.
- **S-3** Una incidencia corresponde a un único envío; un envío puede tener varias incidencias en el tiempo.
- **S-4** Los terceros (clientes, couriers) consultan y, como máximo, registran incidencias de sus propios envíos; nunca asignan ni cambian estados.
- **S-5** La base corporativa es SQL Server y el equipo trabaja en .NET, alineado con el stack existente.
- **S-6** Las notificaciones (correo, webhook) no entran en el primer release.

### Preguntas abiertas
- **P-1** ¿Cómo expone datos el legado: API REST, SOAP o solo base de datos? ¿Hay documentación, SLA y límite de llamadas?
- **P-2** ¿Los 10.000/día se concentran en franjas (por ejemplo, al cierre de rutas)? ¿Cuál es la relación lecturas/escrituras?
- **P-3** ¿Qué puede hacer exactamente cada tercero y cómo se identifica: una credencial por empresa o por usuario?
- **P-4** ¿Qué retención y borrado exige la normativa (legal, protección de datos) para el historial?
- **P-5** ¿Un responsable puede ser externo (un courier) o siempre es personal interno?
- **P-6** ¿Se puede reabrir una incidencia cerrada? ¿Hay SLA de resolución por tipo de motivo?

---

## B) Propuesta técnica

### B.1 Arquitectura de alto nivel

```mermaid
flowchart TB
    WEB["Front web (Angular)"] --> GW
    EXT["Terceros (clientes, couriers)"] --> GW
    WEB -. "login OIDC" .-> IDP["IdP corporativo (OIDC / JWT)"]
    EXT -. "client credentials" .-> IDP
    GW["API Gateway + WAF (TLS, rate limiting)"] --> API["Incidencias API (.NET, monolito modular)"]
    API --> DB[("SQL Server: incidencias, historial, outbox")]
    API --> ACL["LegacyIntegration (Anti-Corruption Layer)"]
    ACL --> CACHE[("Caché Redis")]
    ACL --> LEG["Portal legado Java (solo lectura)"]
    DB -- "relay del outbox" --> BUS[["Cola / bus (RabbitMQ o Service Bus)"]]
    BUS --> WRK["Workers: enriquecimiento, notificaciones"]
```

- **API Gateway + WAF:** punto de entrada único para web y terceros; termina TLS, aplica *rate limiting* por cliente y valida el token antes de llegar a la API.
- **Incidencias API:** *stateless*, escala horizontalmente; concentra reglas de negocio, autorización y auditoría.
- **LegacyIntegration (ACL):** única pieza que conoce el modelo del portal Java y lo traduce al propio ([B.7](#b7-integración-con-el-portal-legado-solo-lectura)).
- **Cola + workers:** sacan del camino crítico lo lento o externo (enriquecer con datos del legado, notificar).

### B.2 Ciclo de vida de una incidencia

```mermaid
stateDiagram-v2
    [*] --> Abierta: operador registra
    Abierta --> Asignada: supervisor asigna
    Asignada --> Asignada: supervisor reasigna
    Asignada --> EnGestion: responsable toma
    EnGestion --> Resuelta: responsable resuelve
    Resuelta --> EnGestion: supervisor rechaza la solución
    Resuelta --> Cerrada: supervisor cierra
    Abierta --> Cancelada: supervisor cancela
    Asignada --> Cancelada: supervisor cancela
    Cerrada --> [*]
    Cancelada --> [*]
```

- Asignar mueve la incidencia de `Abierta` a `Asignada`; reasignar cambia el responsable sin cambiar el estado.
- Las reglas viven en el dominio (igual que la máquina de estados del ejercicio práctico): una transición no permitida responde **409**.
- Cada transición y cada asignación escribe una fila en el historial.
- Reabrir una incidencia `Cerrada` queda pendiente de la pregunta P-6.

### B.3 Autorización por rol

| Acción | Operador | Supervisor | Responsable | Auditor | Tercero |
|---|---|---|---|---|---|
| Registrar incidencia | ✓ | ✓ | — | — | ✓ sus envíos (`incidents.write`) |
| Ver incidencias | las propias | todas | las asignadas | todas (lectura) | sus envíos (`incidents.read`) |
| Asignar / reasignar | — | ✓ | — | — | — |
| Cambiar estado | — | ✓ | sus asignadas (`EnGestion`, `Resuelta`) | — | — |
| Ver historial | — | ✓ | sus asignadas | ✓ | — |

- **Deny by default:** una *fallback policy* de ASP.NET Core exige usuario autenticado en todo endpoint; cada acción declara su *policy* (`[Authorize(Policy = "CanAssign")]`).
- **Control por recurso:** "las propias", "las asignadas" y "sus envíos" se verifican en la capa Application contra el usuario del token, no solo con el rol.
- **Terceros:** el *claim* del cliente filtra todas sus consultas; pedir una incidencia de otro cliente responde **404**, para no revelar que existe.
- El front oculta las acciones que el usuario no puede hacer, pero la autoridad es siempre el backend.

### B.4 Capas y módulos
- **.NET (monolito modular, ver ADR-0001):** módulos `Incidents`, `Auditing`, `LegacyIntegration` y, en un release posterior, `Notifications`. Cada uno con `Api / Application / Domain / Infrastructure`, igual que el ejercicio práctico. Se comunican por interfaces o eventos *in-process*, de modo que un módulo se puede extraer como servicio si algún día se justifica.
- **Front (Angular):** `core/` (auth OIDC, interceptores de token y de errores, *guards* por rol), `shared/` (componentes reutilizables) y `features/` (`incidencias`, `asignacion`, `auditoria`).
- **Pruebas:** unitarias del dominio (ciclo de vida, permisos), integración HTTP con `WebApplicationFactory` y tests de contrato contra el legado.

### B.5 Persistencia y auditoría
- **SQL Server** como almacén transaccional, con EF Core. Tablas principales:
  - `Incidents` (Id, ShipmentRef, ReasonCode, Status, AssigneeId, CreatedBy, CreatedAt, RowVersion)
  - `IncidentHistory` (Id, IncidentId, Action, OldValue, NewValue, ChangedBy, ChangedAt, CorrelationId)
  - `OutboxMessages` (Id, Type, Payload, OccurredAt, ProcessedAt)
- **Historial explícito y append-only:** el dominio genera el registro y se guarda en la misma transacción que el cambio. El usuario de base de la aplicación tiene `DENY UPDATE, DELETE` sobre `IncidentHistory`. Se descartaron las *Temporal Tables* como fuente principal: guardan el estado de la fila, pero no la intención ni el actor del cambio.
- **Concurrencia optimista:** `RowVersion` evita que dos supervisores asignen la misma incidencia a la vez sin enterarse; el segundo recibe **409**.
- **Outbox:** los eventos se guardan en la misma transacción que el cambio y un *relay* los publica a la cola. Así nunca hay un cambio sin evento ni un evento sin cambio.
- **Índices:** `Incidents (Status, AssigneeId, CreatedAt)` para el listado, `Incidents (ShipmentRef)` para buscar por envío e `IncidentHistory (IncidentId, ChangedAt)` para el historial. `IncidentHistory` se particiona por mes cuando el volumen lo pida ([B.6](#b6-capacidad-10000-incidenciasdía)).

### B.6 Capacidad (10.000 incidencias/día)

| Dato | Cálculo | Resultado |
|---|---|---|
| Promedio diario | 10.000 / 86.400 s | ~0,12 escrituras/s (~7 por minuto) |
| Concentrado en 8 h de operación | 10.000 / 28.800 s | ~0,35 escrituras/s |
| Hora pico (supuesto: 3 × la media operativa) | 0,35 × 3 | ~1 escritura/s |
| Lecturas en pico (supuesto: 10 lecturas por escritura) | 1 × 10 | ~10 lecturas/s |
| Incidencias por año | 10.000 × 365 | ~3,65 M filas |
| Historial (~5 eventos por incidencia) | 50.000 × 365 | ~18 M filas/año |

**Conclusión:** el volumen de escritura es moderado para una instancia de SQL Server y no justifica microservicios (ADR-0001). Hay que cuidar tres cosas: índices que cubran el listado, el crecimiento del historial (particionado y archivado) y no llamar al legado de forma síncrona en el camino crítico (caché + cola). La API *stateless* escala horizontalmente si los picos superan lo supuesto (pregunta P-2).

### B.7 Integración con el portal legado (solo lectura)

**Cómo interpretar su estructura.** Es la primera tarea del sprint (*spike* con tiempo acotado):
1. **Inventario de interfaces:** en el código Java se buscan controllers (`@RestController`, `@RequestMapping`), servicios SOAP (`@WebService` o WSDL publicados) y, si existe, la especificación OpenAPI (springdoc/Swagger).
2. **Modelo de datos:** se leen las entidades JPA/Hibernate (`@Entity`, `@Table`, `@Column`, relaciones `@ManyToOne`) o los `hbm.xml`, y se contrastan con el esquema real de la base (`INFORMATION_SCHEMA`) usando un usuario de solo lectura.
3. **Diccionario de datos:** se documentan campos, tipos, códigos de estado y nulos, y se validan con usuarios del portal sobre envíos reales.
4. **Mapeo al modelo propio:** tabla de equivalencias versionada junto al código del ACL. Ejemplo ilustrativo:

| Legado (Java) | Modelo propio | Regla de traducción |
|---|---|---|
| `Envio.nroGuia` (`String`) | `ShipmentRef` | mayúsculas, sin espacios |
| `Envio.estadoCod` (`"E1"`, `"E2"`…) | `ShipmentStatus` (enum) | tabla de equivalencias; código desconocido → `Unknown` y alerta |
| `Envio.fecEntrega` (`java.util.Date`, hora local) | `DeliveryDateUtc` | conversión explícita a UTC |
| `Cliente.id` | `CustomerId` | define el *scope* de cada tercero |

5. **Tests de contrato:** respuestas reales del legado se fijan como tests; si el legado cambia sin aviso, falla el CI y no producción.

**Cómo integrarse:**
- **Orden de preferencia:** (1) API existente del legado a través del ACL; (2) si no hay API, vistas de solo lectura o una réplica de su base; (3) carga *batch* nocturna para datos maestros (clientes, rutas). Nunca se escribe en el legado.
- **Resiliencia:** `HttpClient` tipado con Polly (timeout de 2 s, reintentos con *backoff*, *circuit breaker*) y caché Redis con TTL corto, porque los datos de un envío cambian poco.
- **Degradación:** si el legado no responde, la incidencia se registra igual con el número de envío y queda marcada "pendiente de enriquecer"; un worker completa los datos cuando el legado vuelve.

### B.8 API para web y terceros
- Un único contrato REST `/v1`, documentado con OpenAPI; los terceros entran por el Gateway.
- **Autenticación:** usuarios internos con OIDC (*authorization code* + PKCE); terceros con *client credentials* y *scopes*.
- **Rate limiting** por cliente en el Gateway (**429** al exceder).
- **Idempotencia:** los `POST` aceptan un header `Idempotency-Key`; un reintento devuelve la incidencia original en vez de crear otra.
- **Validación:** FluentValidation en cada DTO, límite de tamaño de payload, y evidencias subidas a *blob storage* con tipo y tamaño validados.

### B.9 Manejo de errores y observabilidad
- **Errores:** formato ProblemDetails (RFC 7807) con `400/401/403/404/409/429/500` y `correlationId`, siguiendo el middleware del ejercicio práctico.
- **Logs:** Serilog estructurado, con el usuario y la incidencia en cada evento de negocio.
- **Métricas (OpenTelemetry → Prometheus o App Insights):** incidencias creadas por minuto, latencia p95, tasa de errores, estado del *circuit breaker* del legado y profundidad de la cola.
- **Trazas distribuidas:** Gateway → API → workers → legado, con el mismo `correlationId`.
- **Alertas:** tasa de errores sobre el umbral, *circuit breaker* abierto y mensajes en la *dead-letter queue*.

---

## C) Decisiones de arquitectura (ADRs)

Ver `docs/adr/`:
- [ADR-0001 — Monolito modular vs microservicios](adr/0001-monolito-modular-vs-microservicios.md)
- [ADR-0002 — JWT vs cookies de sesión](adr/0002-jwt-vs-cookies.md)

---

## D) Enfoque ágil — Sprint plan (2 semanas)

**Objetivo del sprint:** registrar, asignar y seguir incidencias de forma segura y auditada, con una primera versión de la API en producción al cierre de la quincena.

**Capacidad supuesta:** equipo de 4 desarrolladores + 1 QA, con una velocidad de ~32 puntos por sprint.

### User stories

| # | Historia | Tamaño | Puntos | Sprint |
|---|---|---|---|---|
| US-1 | Como **operador** quiero **registrar una incidencia cuando una entrega falla** para que quede constancia y se pueda gestionar. | M | 5 | Compromiso |
| US-2 | Como **supervisor** quiero **asignar un responsable a una incidencia** para que alguien se haga cargo de resolverla. | S | 3 | Compromiso |
| US-3 | Como **supervisor** quiero **cambiar el estado de una incidencia** para reflejar su avance y cerrar las resueltas. | S | 3 | Compromiso |
| US-4 | Como **supervisor** quiero **listar y filtrar incidencias por estado, responsable y fecha** para priorizar el trabajo del día. | M | 5 | Compromiso |
| US-5 | Como **auditor** quiero **ver el historial de cambios de cada incidencia** para saber quién cambió qué y cuándo. | M | 5 | Si sobra capacidad |
| US-6 | Como **supervisor** quiero que **solo usuarios autenticados con el rol adecuado puedan asignar o cambiar estados** para que nadie altere incidencias sin permiso. | L | 8 | Compromiso |
| US-7 | Como **operador** quiero que **los datos del envío se completen desde el portal legado** para no tener que cargarlos a mano. | L | 8 | Próximo sprint |
| US-8 | Como **product owner** quiero **un pipeline de CI/CD con tests automáticos** para liberar cada quincena sin regresiones. | M | 5 | Compromiso |

- **Compromiso:** US-1, US-2, US-3, US-4, US-6 y US-8 = 29 puntos, más el *spike* de interpretación del legado (3 puntos, máximo 2 días) = **32 puntos**.
- El historial se **escribe** desde el primer día (está en la Definition of Done); US-5 es la **pantalla** para consultarlo y entra si sobra capacidad.
- US-7 queda para el sprint siguiente porque depende del resultado del *spike* (riesgo 1).

### Criterios de aceptación

**US-1 — Registrar incidencia**
- **Dado** un operador autenticado, **cuando** registra una incidencia con número de envío y motivo válidos, **entonces** se crea en estado `Abierta` con su usuario como creador y fecha en UTC, y se responde **201**.
- **Dado** un registro sin número de envío o con una descripción de más de 2.000 caracteres, **entonces** se responde **400** con el error de cada campo.
- **Dado** un reintento con el mismo `Idempotency-Key`, **entonces** no se crea una segunda incidencia y se devuelve la original.
- **Dado** que el portal legado no responde, **entonces** la incidencia se crea igual y queda marcada "pendiente de enriquecer".
- Toda creación deja una fila en el historial.

**US-6 — Autenticación y autorización por rol**
- **Dada** una petición sin token o con el token vencido, **entonces** se responde **401**.
- **Dado** un usuario con rol Operador, **cuando** intenta asignar o cambiar el estado de una incidencia, **entonces** se responde **403** y la incidencia no cambia.
- **Dado** un supervisor, **cuando** asigna un responsable, **entonces** se responde **200** y el historial registra la asignación con su usuario.
- **Dado** un tercero con *scope* `incidents.read`, **cuando** pide una incidencia de otro cliente, **entonces** se responde **404**.

### Definition of Done
- Código revisado en un PR y fusionado a `main`.
- Tests unitarios y de integración en verde en CI.
- Endpoints documentados en OpenAPI.
- Todo cambio de estado o asignación queda en el historial.
- Desplegado en el ambiente de QA y validado por el PO. Lo que no esté terminado al cierre se libera oculto tras un *feature flag*.

### Riesgos

| # | Riesgo | Impacto | Mitigación |
|---|---|---|---|
| 1 | El legado Java está poco documentado o es inestable | Retrasa US-7 y los datos del envío | *Spike* al inicio del sprint, ACL con *circuit breaker* y caché, registro sin depender del legado |
| 2 | Los picos superan lo supuesto si todo es síncrono | Latencia alta en horas de cierre | Trabajo pesado a cola + workers, pruebas de carga con el volumen de B.6 |
| 3 | Historial inconsistente si se escribe fuera de la transacción | Pérdida de trazabilidad (auditoría) | Historial en la misma transacción, `DENY UPDATE/DELETE`, Outbox para eventos |
| 4 | Alcance de terceros mal definido | Exposición de datos de otros clientes | Cerrar la pregunta P-3 antes de abrir la API pública; filtro por cliente con tests |
| 5 | Roles y clientes del IdP dependen de otro equipo | Bloquea US-6 | Pedir la configuración el día 1; mientras tanto, IdP local (Keycloak en Docker) con los mismos roles |
