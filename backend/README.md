# Backend — Helpdesk API (.NET 8)

API REST de Tickets de Soporte en arquitectura por capas.

```
backend/
├── src/
│   ├── Helpdesk.Domain/          # Entidades, enums, reglas de negocio (máquina de estados)
│   ├── Helpdesk.Application/     # Casos de uso, DTOs, validación, abstracciones (puertos)
│   ├── Helpdesk.Infrastructure/  # EF Core + SQLite, repositorios, migraciones, reloj
│   └── Helpdesk.Api/             # Controllers, middleware de errores, Swagger, DI, Serilog
└── tests/
    └── Helpdesk.Tests/           # xUnit + FluentAssertions (dominio, servicios, validadores)
```

## Comandos
```bash
dotnet restore
dotnet run --project src/Helpdesk.Api      # API + Swagger en http://localhost:5184/swagger
dotnet test                                # 24 tests
```

## Notas
- Persistencia **SQLite** con migraciones EF Core; se aplica `Migrate()` y se siembran datos al arranque.
- Usuario actual desde el header **`X-User`** (stub de auth, `ICurrentUser`).
- Errores consistentes vía middleware: `400 / 404 / 409 / 500`.

Decisiones y trade-offs: ver [../docs/backend-decisions.md](../docs/backend-decisions.md).
