# ADR-0001 — Monolito modular vs microservicios

**Estado:** Aceptado

**Contexto:** Módulo de incidencias con picos de 10.000/día, equipo acotado y releases
quincenales. Hay tentación de arrancar con microservicios por la escala, pero el dominio
todavía está poco definido y el equipo es pequeño.

**Decisión:** Empezar con un **monolito modular** en .NET (módulos `Incidents`, `Auditing`,
`Notifications`, `LegacyIntegration`, cada uno con sus capas), desplegado como una sola
unidad y escalado horizontalmente. El trabajo asíncrono pesado se delega a colas + workers.

**Consecuencias:**
- (+) Menor complejidad operativa (un despliegue, una BD, debugging simple) → velocidad de entrega acorde a releases quincenales.
- (+) Límites de módulo claros permiten **extraer un microservicio** más adelante si uno lo justifica (p. ej. Notifications).
- (−) Escalado por módulo no es independiente; se mitiga moviendo lo costoso a workers.
- (−) Requiere disciplina para no acoplar módulos (revisión de dependencias en CI).
