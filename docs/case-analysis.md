# Caso de Análisis — Módulo de Gestión de Incidencias (Logística)

Escenario: módulo de incidencias para entregas fallidas, integrado con sistemas
existentes (portal legado en Java, solo lectura), con auditoría, picos de
**10.000 incidencias/día**, API para web y terceros, *secure-by-default*, Scrum con
releases quincenales.

---

## A) Requerimientos

### Funcionales (RF)
1. **RF-01** Un operador puede crear una incidencia al fallar una entrega (datos de envío, motivo, evidencia).
2. **RF-02** Un supervisor puede cambiar el estado y **asignar un responsable**.
3. **RF-03** El sistema registra **historial de cambios** (quién, qué, cuándo, valor anterior/nuevo) — auditoría.
4. **RF-04** Listado con filtros (estado, responsable, fecha, ruta/zona), búsqueda y paginación.
5. **RF-05** Consulta de datos del envío desde el **portal legado Java** (solo lectura) para enriquecer la incidencia.
6. **RF-06** API pública para **terceros** (clientes/couriers) con sus credenciales y alcance acotado.
7. **RF-07** Notificación al asignar/resolver una incidencia (correo o webhook).

### No funcionales (RNF)
1. **RNF-01 Rendimiento/escala:** soportar el pico de 10.000 incidencias/día (~picos de varias req/s) con latencia p95 < 500 ms en lecturas.
2. **RNF-02 Seguridad (secure-by-default):** autenticación obligatoria, **autorización por rol** (Operador/Supervisor/Tercero), validación de entrada, HTTPS, secretos fuera del código.
3. **RNF-03 Auditoría inmutable:** el historial no se puede editar ni borrar; retención configurable.
4. **RNF-04 Observabilidad:** logs estructurados, métricas y trazas distribuidas con `correlationId`.
5. **RNF-05 Disponibilidad:** objetivo 99.5%; degradación controlada si el legado no responde.
6. **RNF-06 Mantenibilidad:** arquitectura por capas/módulos, tests automatizados, CI/CD.
7. **RNF-07 Versionado de API:** contrato estable para terceros (`/v1`), cambios no rompientes.

### Supuestos y preguntas abiertas (mínimo 5)
- **Supuesto:** el portal legado expone una API/DB de solo lectura accesible desde la red interna. **Pregunta:** ¿es REST, SOAP o acceso directo a BD? ¿SLA y límites de rate?
- **Supuesto:** los "responsables" son usuarios internos ya existentes en un IdP. **Pregunta:** ¿hay Azure AD/Keycloak corporativo para SSO, o gestionamos usuarios?
- **Pregunta:** ¿los 10.000/día son uniformes o concentrados (picos horarios)? ¿Cuál es el ratio lectura/escritura?
- **Pregunta:** ¿qué necesitan exactamente los terceros (solo consulta, o también crear/actualizar)? ¿Por cliente o global?
- **Pregunta:** ¿requisitos de retención/borrado de datos (GDPR/legal) para la auditoría?
- **Pregunta:** ¿las notificaciones son inmediatas (push/webhook) o batch? ¿Canales (email, SMS, sistema interno)?

---

## B) Propuesta técnica

### Arquitectura de alto nivel (por componentes)
```
                 ┌────────────┐        ┌──────────────────────┐
 Front Web (SPA) │            │        │  IdP / OAuth2 (JWT)  │
 Terceros (API)  │ API Gateway│◀──────▶│  autz por rol/scope  │
                 │  + WAF     │        └──────────────────────┘
                 └─────┬──────┘
                       │ REST /v1 (HTTPS, JWT)
              ┌────────▼─────────┐     publica eventos     ┌──────────────┐
              │  Incidencias API │ ─────────────────────▶  │ Cola/Bus     │
              │ (.NET, modular)  │                         │ (RabbitMQ/SB)│
              └───┬──────────┬───┘                         └──────┬───────┘
       EF Core    │          │  Anti-Corruption Layer             │
                  ▼          ▼  (solo lectura)             ┌──────▼───────┐
          ┌─────────────┐  ┌──────────────┐               │ Workers:     │
          │ SQL Server  │  │ Portal legado│               │ notif./proj. │
          │ + Audit     │  │ Java (RO)    │               └──────────────┘
          └─────────────┘  └──────────────┘
```

### Capas / módulos
- **.NET (monolito modular):** módulos `Incidents`, `Auditing`, `Notifications`, `LegacyIntegration`. Cada uno con `Api / Application / Domain / Infrastructure` (igual que el ejercicio práctico). Comunicación entre módulos por interfaces o eventos in-process; preparado para extraer a microservicio si un módulo lo justifica.
- **Front:** Angular con `core / shared / features` (incidencias, asignación, auditoría), guards por rol, interceptores de auth y errores.

### Persistencia y auditoría
- **SQL Server** como almacén transaccional. Auditoría con tabla `IncidentHistory` **append-only** alimentada por el dominio (evento de cambio) o **Temporal Tables** de SQL Server para historial automático por fila. La auditoría se escribe en la misma transacción que el cambio para garantizar consistencia.
- Índices por estado/responsable/fecha; particionado o archivado por fecha si el volumen lo requiere.

### Integración con el legado
- **Anti-Corruption Layer (ACL)** sobre el portal Java: un cliente dedicado en `LegacyIntegration` que traduce el modelo legado al nuestro, con **caché** (los datos de envío cambian poco) y *timeouts*/*circuit breaker* (Polly) para no propagar caídas. Solo lectura → sin escrituras al legado.
- Para cargas masivas o sincronización periódica, **proceso batch** nocturno; para eventos en tiempo casi real, **colas**.

### Manejo de errores y observabilidad
- Errores HTTP consistentes (`400/401/403/404/409/422/500`) con `correlationId`.
- **Logs** estructurados (Serilog), **métricas** (Prometheus/App Insights: throughput, latencia, errores) y **trazas** distribuidas (OpenTelemetry) atravesando Gateway → API → workers.
- Alertas sobre tasa de error y latencia del legado; *dead-letter queue* para mensajes fallidos.

### Escala (10.000/día)
- API *stateless* detrás del Gateway → **escalado horizontal**. Trabajo pesado (notificaciones, proyecciones, llamadas al legado) movido a **colas + workers** para absorber picos. Lecturas calientes con caché.

---

## C) ADRs

Ver `docs/adr/`:
- [ADR-0001 — Monolito modular vs microservicios](adr/0001-monolito-modular-vs-microservicios.md)
- [ADR-0002 — JWT vs cookies de sesión](adr/0002-jwt-vs-cookies.md)

---

## D) Enfoque ágil — Sprint plan (2 semanas)

**Objetivo del sprint:** habilitar el alta y seguimiento de incidencias con auditoría
y autenticación por rol, sobre una primera versión de la API.

### User stories
| # | Historia | Estimación |
|---|---|---|
| US-1 | Como **operador** quiero **crear una incidencia** cuando una entrega falla para registrar el problema. | M |
| US-2 | Como **supervisor** quiero **cambiar el estado** de una incidencia para reflejar su avance. | S |
| US-3 | Como **supervisor** quiero **asignar un responsable** para que alguien la gestione. | S |
| US-4 | Como **usuario** quiero **listar y filtrar** incidencias (estado, responsable, fecha) para encontrarlas rápido. | M |
| US-5 | Como **auditor** quiero un **historial de cambios** por incidencia para trazabilidad. | M |
| US-6 | Como **sistema** quiero **autenticación con JWT y autorización por rol** para ser *secure-by-default*. | L |
| US-7 | Como **operador** quiero **ver datos del envío** (desde el legado) al crear la incidencia para no recargarlos. | L |
| US-8 | Como **equipo** quiero **CI/CD con tests** para entregar con calidad cada quincena. | M |

### Criterios de aceptación (2 historias)

**US-1 — Crear incidencia**
- Dado un operador autenticado, cuando envía datos válidos (envío, motivo), entonces se crea con estado `Open`, `CreatedBy` = usuario y `CreatedAt` en UTC.
- Si faltan campos requeridos o exceden longitudes, responde `400` con los errores por campo.
- La creación queda registrada en el historial (US-5).

**US-6 — Auth + autorización por rol**
- Toda petición sin token válido responde `401`.
- Un Operador no puede cambiar estados de incidencias ajenas que requieran rol Supervisor → `403`.
- Los terceros sólo acceden a los endpoints/datos de su *scope*.

### Riesgos (mínimo 3)
1. **Integración con el legado Java** poco documentada o inestable → mitigación: ACL + *circuit breaker* + caché; spike técnico temprano en el sprint.
2. **Picos de carga (10.000/día)** podrían degradar la API si todo es síncrono → mitigación: mover trabajo a colas/workers y pruebas de carga.
3. **Auditoría inconsistente** si se escribe fuera de la transacción → mitigación: historial en la misma transacción o Temporal Tables.
4. **Alcance de terceros mal definido** (riesgo de seguridad/exposición) → mitigación: cerrar requerimiento US-6/RF-06 antes de exponer la API pública.
