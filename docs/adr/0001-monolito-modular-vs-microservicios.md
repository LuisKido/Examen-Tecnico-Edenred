# ADR-0001 — Monolito modular vs microservicios

- **Estado:** Aceptado.
- **Contexto:** picos de 10.000 incidencias/día, equipo acotado, releases quincenales y un dominio todavía poco definido; la escala tienta a arrancar con microservicios.
- **Decisión:** **monolito modular** en .NET (módulos `Incidents`, `Auditing`, `Notifications`, `LegacyIntegration`, cada uno con sus capas), un solo despliegue escalado horizontalmente; el trabajo asíncrono pesado va a colas + workers.
- **Consecuencias:**
  - (+) Menor complejidad operativa (un despliegue, una BD, debugging simple), acorde a releases quincenales.
  - (+) Límites de módulo claros permiten extraer un microservicio más adelante si se justifica (p. ej. Notifications).
  - (−) El escalado por módulo no es independiente; se mitiga moviendo lo costoso a workers.
  - (−) Exige disciplina para no acoplar módulos (revisión de dependencias en CI).
