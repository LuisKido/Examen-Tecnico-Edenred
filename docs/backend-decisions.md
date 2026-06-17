# Backend — Decisiones y trade-offs

- **Arquitectura en capas (Clean Architecture):** `Domain` → `Application` → `Infrastructure` → `API`. Las dependencias apuntan hacia adentro; el dominio no conoce EF Core ni ASP.NET. Esto facilita testear casos de uso y reglas sin levantar la base ni el host.
- **Reglas de negocio en el dominio, no en el servicio:** la máquina de estados del ticket (`Ticket.ChangeStatus`) vive en la entidad y lanza `InvalidStatusTransitionException`. El servicio sólo orquesta. Así la regla queda en un único lugar y se prueba de forma aislada.
- **Manejo de errores global por middleware:** un único `ExceptionHandlingMiddleware` traduce excepciones a códigos consistentes — `400` (validación), `404` (no encontrado), `409` (conflicto de estado), `500` (inesperado) — con un cuerpo `ApiError` uniforme y `traceId` para correlacionar con los logs.
- **Validación con FluentValidation vía filtro:** un `ValidationFilter` ejecuta el validador correspondiente antes del action. Se eligió sobre DataAnnotations por reglas más expresivas y testeables; los validadores se registran automáticamente desde el ensamblado.
- **DTOs y anti-overposting:** los endpoints reciben DTOs acotados (`CreateTicketDto`, `UpdateTicketStatusDto`, …) y nunca la entidad. El cliente no puede setear `Id`, `Status`, `CreatedAt` ni `CreatedBy`; el estado inicial siempre es `Open` y el creador se toma del header `X-User`.
- **Seguridad preparada para auth:** `ICurrentUser` se resuelve del header `X-User` (stub). Cambiar a JWT real sólo implica reemplazar esa implementación en la capa API, sin tocar Application/Domain.
- **Mapeo manual en vez de AutoMapper:** mapeos explícitos (`MappingExtensions`) sin reflexión — menos magia, más fáciles de depurar y sin dependencia extra. Dado el tamaño del modelo, el costo de mantenerlos es bajo.
- **Persistencia EF Core con proveedor configurable (SQLite ↔ SQL Server):** por defecto **SQLite** (SQL real y persistente sin instalar servidor → *clone-and-run*), con `Migrate()` + seed al arranque. Cambiando `DatabaseProvider` a `SqlServer` en `appsettings.json`, la misma API corre contra **SQL Server Express** (crea la base `HelpdeskApp` desde el modelo con `EnsureCreated()`) sin tocar código — útil para validar un escenario tipo producción. Los enums se guardan como `string` para legibilidad. Como la abstracción es EF Core, ningún repositorio ni servicio cambia entre proveedores.
- **Reloj inyectable (`IClock`):** desacopla `DateTime.UtcNow` para tests deterministas de fechas (`CreatedAt`/`UpdatedAt`).
- **Logging estructurado (Serilog):** request logging + eventos de negocio (creación, cambio de estado, comentario) y errores. Listo para sumar sinks (Seq, archivo) sin tocar el código.

## Trade-offs asumidos
- **Repository sobre `DbContext`** (en lugar de exponer `IQueryable`): aísla EF de la capa de aplicación a costo de algo de código repetido. Se priorizó la testabilidad y el límite de capas.
- **SQLite en el ejercicio** prioriza la facilidad de ejecución; la sección `/db` entrega el modelo y las consultas formales en **T-SQL para SQL Server**.
- **Sin autenticación real**: fuera de alcance del ejercicio; se dejó el punto de extensión (`ICurrentUser`) y el header documentado en Swagger.
