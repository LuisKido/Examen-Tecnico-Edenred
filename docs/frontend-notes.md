# Frontend — Notas

App Angular 20 (standalone components + signals) que consume la API de Tickets.

## Cómo correr

```bash
cd frontend
npm install
npm start          # ng serve en http://localhost:4200
```

El backend debe estar corriendo en `http://localhost:5184`. El archivo `proxy.conf.json`
reenvía `/api` → backend, por lo que **no hay problemas de CORS en desarrollo** y la app
usa rutas relativas (`environment.apiBaseUrl = '/api'`).

Build de producción:
```bash
npm run build      # genera dist/frontend
```

## Estructura de carpetas

```
src/app/
├── core/                      # lógica transversal (sin UI)
│   ├── models/                # interfaces/tipos espejo de los DTOs del backend
│   ├── services/              # TicketsService (HttpClient), Notification, CurrentUser
│   └── interceptors/          # x-user (trazabilidad) y error (manejo centralizado)
├── shared/                    # componentes y utilidades reutilizables
│   ├── components/badge/      # badge de estado/prioridad
│   ├── components/spinner/    # indicador de carga accesible
│   └── labels.ts              # etiquetas legibles (ES)
├── features/tickets/          # feature por pantalla (lazy-loaded)
│   ├── ticket-list/           # listado: filtros, búsqueda (debounce), paginación
│   ├── ticket-create/         # alta con formulario reactivo + validaciones
│   └── ticket-detail/         # detalle + comentarios + cambio de estado
├── app.ts / app.html          # shell: navbar (selector de usuario) + toasts
├── app.config.ts              # providers: router + HttpClient con interceptores
└── app.routes.ts              # rutas con loadComponent (lazy)
```

## Decisiones

- **Estado con signals** (no se agregó NgRx): el alcance es una pantalla CRUD; los
  signals locales por componente + servicios `providedIn: 'root'` cubren el caso sin
  el boilerplate de una librería de estado.
- **Interceptores HTTP**: `x-user` agrega el header de trazabilidad en cada request;
  `error` traduce los códigos del backend (`400/404/409/500`) a mensajes amigables y
  los muestra como *toast* (no se usa `alert()`).
- **Ordenamiento server-side**: los encabezados de la tabla (Título, Prioridad, Estado,
  Creado) son clicables; alternan el campo y la dirección (`sortBy`/`desc`) y se reflejan
  con un indicador ▲/▼ y `aria-sort` para accesibilidad. El backend resuelve el orden.
- **Manejo de estados de UI**: cada vista contempla *loading* (spinner), *error*
  (con reintento) y *vacío* — se evitan las "pantallas en blanco".
- **Transiciones de estado**: el detalle sólo ofrece los estados válidos siguientes
  (espejo de la máquina de estados del dominio), evitando que el usuario provoque un 409.
- **Responsive**: la tabla del listado colapsa a tarjetas en móvil vía CSS (sin librería).
- **Accesibilidad básica**: `label` en todos los inputs, `aria-live` en toasts y
  spinner, foco visible, `sr-only` para etiquetas no visuales.

## 3 mejoras futuras

1. **Caching / revalidación** de la lista (ej. con un store de signals o TanStack Query)
   para no re-pedir al backend en cada navegación de ida/vuelta al detalle.
2. **Optimistic updates** en cambio de estado y comentarios con *rollback* si la API falla
   (hoy el comentario ya se agrega localmente; extenderlo al cambio de estado).
3. **Sincronizar paginación/filtros con la URL** (query params) para enlaces compartibles
   y soporte de botón "atrás"; además, tests de componente con Testing Library.
