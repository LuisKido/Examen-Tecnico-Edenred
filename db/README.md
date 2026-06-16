# Sección 3 — Base de Datos

Modelo relacional, consultas y análisis de performance para el dominio de Tickets.
Objetivo principal: **SQL Server** (probado con SQL Server Express + SSMS).
Se incluye además una variante **SQLite** ejecutable.

## Archivos

| Archivo | Contenido |
|---|---|
| `00_create_database.sql` | Crea la base `HelpdeskDb` |
| `01_schema_sqlserver.sql` | **Parte A** — DDL (Users, Tickets, Comments) + PK/FK + índices + datos demo |
| `02_queries_sqlserver.sql` | **Parte B** — las 4 consultas (JOIN, GROUP BY, paginación) |
| `03_performance.sql` | **Parte C** — 2 índices propuestos, cómo validar y antipatrón |
| `04_sqlite.sql` | Variante SQLite equivalente (esquema + consultas) ejecutable de una sola corrida |

## Instructivo — SQL Server Express / SSMS

1. Abre **SQL Server Management Studio** y conéctate a tu instancia (ej. `.\SQLEXPRESS` o `localhost\SQLEXPRESS`).
2. Abre y ejecuta **`00_create_database.sql`** (crea `HelpdeskDb`).
3. Asegúrate de tener seleccionada la base `HelpdeskDb` (menú desplegable de la barra, o `USE HelpdeskDb;`).
4. Ejecuta en orden:
   1. `01_schema_sqlserver.sql`
   2. `02_queries_sqlserver.sql`
   3. `03_performance.sql`
5. Para ver el beneficio de los índices: activa **Include Actual Execution Plan** (`Ctrl+M`) antes de correr `02_queries_sqlserver.sql`.

> Variante SQLite: `sqlite3 helpdesk.db < 04_sqlite.sql` (o ejecutarlo desde DB Browser for SQLite).

---

## Parte A — Modelo lógico

```
Users (Id PK, Email UNIQUE, DisplayName)
   │
   │ 1        (Tickets.CreatedBy → Users.Id)
   ▼ N
Tickets (Id PK, Title, Description, Priority, Status, CreatedAt, UpdatedAt, CreatedBy FK)
   │
   │ 1        (Comments.TicketId → Tickets.Id, ON DELETE CASCADE)
   ▼ N
Comments (Id PK, TicketId FK, Text, CreatedAt, CreatedBy FK → Users.Id)
```

Decisiones de tipos:
- **Claves**: `UNIQUEIDENTIFIER` con `NEWSEQUENTIALID()` (evita fragmentación del índice clúster frente a `NEWID()`).
- **Priority/Status**: `NVARCHAR(20)` con `CHECK` constraint en vez de enteros mágicos → datos legibles y autovalidados a nivel de motor.
- **Fechas**: `DATETIME2(0)` en UTC.
- **Integridad**: FK de `Comments→Tickets` con `ON DELETE CASCADE`; FK de `CreatedBy→Users` (sin cascada, un usuario no se borra al borrar tickets).

## Parte B — Consultas

1. **Listado paginado** por `Status`/`Priority` con total de comentarios y nombre del creador → `INNER JOIN Users` + `LEFT JOIN Comments` + `GROUP BY` + `OFFSET/FETCH`.
2. **Top 5** creadores del último mes → `GROUP BY` usuario, `TOP (5)`, rango de fecha **SARGable**.
3. **Búsqueda** `q` en Title/Description → `LIKE` (la collation por defecto de SQL Server es *case-insensitive*).
4. **Atrasados** → `Status <> 'Closed'` y `CreatedAt < DATEADD(DAY, -@Dias, ...)`.

## Parte C — Performance

**Índice 1 — `IX_Tickets_Status_Priority (Status, Priority) INCLUDE (Title, CreatedAt, CreatedBy)`**
El listado principal filtra por estado y prioridad y ordena por fecha. El índice compuesto resuelve el `WHERE` con un *seek*; las columnas en `INCLUDE` lo hacen *covering*, evitando *key lookups* a la tabla.

**Índice 2 — `IX_Comments_TicketId (TicketId)`**
El conteo de comentarios hace `JOIN`/`COUNT` por `TicketId`. Indexar la FK convierte el *scan* de `Comments` en *seek* y acelera también los `DELETE` en cascada.

**Cómo validar la mejora**
- Plan de ejecución real (antes: *scan* + muchos *logical reads*; después: *seek*, menos lecturas, sin *key lookup* si es covering).
- `SET STATISTICS IO ON` / `SET STATISTICS TIME ON` → comparar *logical reads* y tiempo antes/después.
- DMVs de índices faltantes: `sys.dm_db_missing_index_details`.

**Antipatrón**
Aplicar funciones sobre la columna filtrada (`YEAR(CreatedAt) = 2026`, `LOWER(Title) LIKE …`) la vuelve *no SARGable* e impide el uso del índice → *scan* completo. También `SELECT *` rompe los índices *covering* y transfiere columnas innecesarias. Corrección: comparar la columna contra un **rango** y seleccionar **solo las columnas necesarias**.
