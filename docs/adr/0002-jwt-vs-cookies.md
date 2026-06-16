# ADR-0002 — JWT (Bearer) vs cookies de sesión

**Estado:** Aceptado

**Contexto:** La API debe servir a un **front web** y a **terceros**, ser
*secure-by-default* con autorización por rol/scope, y escalar horizontalmente
(API *stateless* detrás de un Gateway).

**Decisión:** Usar **OAuth2/OpenID Connect con JWT (Bearer)** emitidos por un IdP.
La autorización se basa en *claims* de rol y *scopes*. El front guarda el token de
forma segura y lo envía en `Authorization: Bearer`.

**Consecuencias:**
- (+) *Stateless*: cualquier instancia valida el token sin estado compartido → escala simple.
- (+) Modelo único para web y terceros (scopes acotan a cada cliente).
- (+) Interoperable y estándar (validación por firma, expiración, *audience*).
- (−) Revocación no inmediata → mitigar con expiraciones cortas + *refresh tokens*.
- (−) Riesgo de XSS si el token se guarda mal en el browser → mitigar con almacenamiento seguro/cookie `HttpOnly` para el refresh y CSP.

> En el ejercicio práctico la autenticación se simula con el header `X-User`
> (`ICurrentUser`), dejando este ADR como el camino real de producción.
