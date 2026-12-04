# ADR-0002 — JWT (Bearer) vs cookies de sesión

- **Estado:** Aceptado.
- **Contexto:** la API sirve a un front web y a terceros, debe ser *secure-by-default* con autorización por rol/scope y escalar horizontalmente (API *stateless* tras un Gateway).
- **Decisión:** **OAuth2/OIDC con JWT (Bearer)** emitidos por un IdP; autorización por *claims* de rol y *scopes*. En el ejercicio práctico se simula con el header `X-User` (`ICurrentUser`).
- **Consecuencias:**
  - (+) *Stateless*: cualquier instancia valida el token sin estado compartido, lo que simplifica escalar.
  - (+) Un único modelo, estándar e interoperable, para web y terceros (los scopes acotan a cada cliente).
  - (−) La revocación no es inmediata: se mitiga con expiraciones cortas y *refresh tokens*.
  - (−) Riesgo de XSS si el token se guarda mal: refresh en cookie `HttpOnly` y CSP.
