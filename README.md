# Examen Técnico Fullstack — Helpdesk de Tickets de Soporte

Solución completa al examen: **API REST .NET 8** en arquitectura por capas, **front-end Angular 20**,
**scripts SQL** (SQL Server + SQLite) y el **caso de análisis** de negocio.

```
.
├── backend/    API REST .NET 8 (Domain / Application / Infrastructure / API) + tests xUnit
├── frontend/   App Angular 20 (standalone + signals)
├── db/         Scripts SQL (DDL, consultas, performance) + instructivo y respuestas
└── docs/       Decisiones, caso de análisis, ADRs, notas de front, capturas
```

## Requisitos

| Herramienta | Versión usada | Para |
|---|---|---|
| .NET SDK | 8 o superior (probado con SDK 9 compilando `net8.0`) | Backend |
| Node.js | 20+ (probado con 22) | Frontend |
| npm | 10+ | Frontend |
| SQL Server Express + SSMS *(opcional)* | — | Sección DB (T-SQL). El backend usa SQLite y no lo requiere. |

## Cómo ejecutar

### 1) Backend (API)
```bash
cd backend
dotnet restore
dotnet run --project src/Helpdesk.Api
```
- Por defecto usa **SQLite**: aplica migraciones EF Core y siembra datos en `helpdesk.db`. No requiere instalar nada.
- API en **http://localhost:5184** · Swagger en **http://localhost:5184/swagger**.
- Tests: `dotnet test` (31 tests: unitarios + integración).

#### Proveedor de base de datos configurable (SQLite ↔ SQL Server)
La persistencia se elige por configuración en `backend/src/Helpdesk.Api/appsettings.json`,
sin tocar código — útil para pasar de un entorno local a uno tipo producción:

| `DatabaseProvider` | Comportamiento | Requisitos |
|---|---|---|
| `"Sqlite"` *(por defecto)* | Archivo `helpdesk.db`, migraciones EF Core | Ninguno (clone-and-run) |
| `"SqlServer"` | Crea la base `HelpdeskApp` y su esquema desde el modelo EF (`EnsureCreated`) | SQL Server / SQL Express corriendo |

Para usar **SQL Server Express**:
```jsonc
// appsettings.json
"DatabaseProvider": "SqlServer",
"ConnectionStrings": {
  "Sqlite": "Data Source=helpdesk.db",
  "SqlServer": "Server=localhost\\SQLEXPRESS;Database=HelpdeskApp;Trusted_Connection=True;TrustServerCertificate=True;"
}
```
- Ajusta `Server=` con el nombre de tu instancia (el mismo que usas en SSMS). La barra va **doble** (`\\`) en JSON.
- La base `HelpdeskApp` se crea **automáticamente** al arrancar (con tablas y datos de ejemplo); no hay que crearla a mano.
- Se usa un nombre distinto (`HelpdeskApp`) al de los scripts de la Sección 3 (`HelpdeskDb`) para que no colisionen: son modelos diferentes.
- Para autenticación SQL en vez de Windows: `...;User Id=sa;Password=TuPassword;TrustServerCertificate=True;`.

### 2) Frontend (Angular)
```bash
cd frontend
npm install
npm start
```
- App en **http://localhost:4200**. `proxy.conf.json` reenvía `/api` al backend (sin CORS en dev).
- Levantá primero el backend.

### 3) Base de datos (Sección 3)
Ver **[db/README.md](db/README.md)** — instructivo para SQL Server Express/SSMS y variante SQLite.

## Autenticación (stub)
La API toma el usuario del header **`X-User`** (email). Swagger permite enviarlo (botón *Authorize*);
el front lo agrega automáticamente y ofrece un selector de usuario en la barra superior.

## Endpoints principales

| Método | Ruta | Descripción |
|---|---|---|
| `GET` | `/api/tickets?status=&priority=&q=&page=&pageSize=&sortBy=&desc=` | Listado con filtros, búsqueda, orden y paginación |
| `GET` | `/api/tickets/{id}` | Detalle de un ticket con comentarios |
| `POST` | `/api/tickets` | Crear ticket (estado inicial `Open`) |
| `PUT` | `/api/tickets/{id}` | Actualizar campos principales |
| `PATCH` | `/api/tickets/{id}/status` | Cambiar estado (valida la máquina de estados) |
| `GET` | `/api/tickets/{id}/comments` | Comentarios del ticket |
| `POST` | `/api/tickets/{id}/comments` | Agregar comentario |

Códigos: `200/201` OK · `400` validación · `404` no encontrado · `409` transición de estado inválida · `500` error inesperado.

### Ejemplos de request

Crear ticket:
```bash
curl -X POST http://localhost:5184/api/tickets \
  -H "Content-Type: application/json" -H "X-User: ana@corp.com" \
  -d '{"title":"No carga el portal","description":"El portal devuelve error 500 intermitente.","priority":"High"}'
```

Cambiar estado (Open → InProgress):
```bash
curl -X PATCH http://localhost:5184/api/tickets/{id}/status \
  -H "Content-Type: application/json" -H "X-User: ana@corp.com" \
  -d '{"status":"InProgress"}'
```

Agregar comentario:
```bash
curl -X POST http://localhost:5184/api/tickets/{id}/comments \
  -H "Content-Type: application/json" -H "X-User: luis@corp.com" \
  -d '{"text":"Escalado a infraestructura."}'
```

> Colección Postman lista para importar: **[docs/helpdesk.postman_collection.json](docs/helpdesk.postman_collection.json)**.

## Máquina de estados de un ticket
```
Open ──▶ InProgress ──▶ Resolved ──▶ Closed
  ▲          │              │           │
  └──────────┘ (reabrir)    └─(reabrir)─┘ ──▶ Open
```
Transiciones fuera de este grafo devuelven **409 Conflict**.

## Documentación
- [docs/backend-decisions.md](docs/backend-decisions.md) — decisiones y trade-offs del backend
- [docs/frontend-notes.md](docs/frontend-notes.md) — estructura del front y mejoras futuras
- [docs/case-analysis.md](docs/case-analysis.md) — caso de análisis (requerimientos, propuesta, sprint)
- [docs/adr/](docs/adr/) — ADRs (monolito modular vs microservicios · JWT vs cookies)
- [db/README.md](db/README.md) — modelo, consultas y performance

## Stack
**Backend:** .NET 8 · EF Core (SQLite) · FluentValidation · Serilog · Swagger · xUnit + FluentAssertions
**Frontend:** Angular 20 · TypeScript · RxJS · Signals · SCSS
**DB:** SQL Server (T-SQL) / SQLite
