# Observabilidad

![Observabilidad: seguir una reserva de punta a punta](img/09-observabilidad.svg)

## X-Correlation-Id

Una reserva pasa por varios servicios. Para poder seguirla, todos usan el mismo identificador:

1. **El gateway** (`gateway/src/proxy.ts`) acepta el `X-Correlation-Id` que manda el cliente si tiene un formato válido
   (letras, números y `. : _ -`, hasta 100 caracteres); si no, crea uno nuevo (UUID). Lo devuelve en la respuesta y lo
   reenvía al servicio de destino.
2. **Cada microservicio** (`comun/correlacion.ts`) lo guarda en `AsyncLocalStorage` mientras atiende la petición.
3. **Las llamadas a otros servicios** (`comun/http.ts` para REST y `comun/grpc.ts` para gRPC) lo envían en la cabecera.
   Así toda la saga queda con el mismo id.
4. **El outbox** también lo guarda en cada evento, para relacionar un evento con la petición que lo generó.

## Logs

Cada servicio escribe una línea JSON por petición:

```json
{"servicio":"gateway","metodo":"POST","ruta":"/api/v3/reservas","destino":"booking","status":201,"ms":412,"correlation_id":"…"}
```

En Azure Container Apps esas líneas llegan a Log Analytics. Para ver una reserva completa se filtra por su
`correlation_id`. La app móvil también manda un `X-Correlation-Id` por petición.

## Salud

| Ruta | Quién responde | Qué dice |
|---|---|---|
| `GET /api/v3/health` y `/api/v3/atracciones/health` | Gateway | Salud **agregada** del nodo (la que usa Booking) |
| `GET /api/v1/health` | Cada microservicio | Si está vivo y si su base responde |

**Cómo se calcula la salud agregada** (`gateway/src/salud.ts`):

- El gateway consulta a los 12 microservicios en paralelo, con 1,5 s de espera máxima para cada uno.
- **DOWN (503):** cae uno crítico (catálogo, inventario o reservas), porque sin ellos Booking no puede mostrar ni reservar.
- **DEGRADED:** cae cualquier otro servicio.
- **UP:** responden todos.
- La respuesta incluye `dependencias` con el estado y la latencia de cada servicio. Este campo no rompe el contrato.

## Métricas y monitor

- **API de la tienda (Vercel):** guarda métricas HTTP por minuto (latencia p50, p95 y p99, y errores) en `ops.metrica_http`,
  e incidentes y Core Web Vitals de la web.
  - Objetivos: disponibilidad de 99,5 % o más, y p95 de 1 s o menos.
  - Detalle en `docs/OBSERVABILIDAD.md`.
- **Monitor sintético:** `.github/workflows/keepalive.yml` consulta la salud de la API de la tienda cada 5 minutos y avisa
  si falla.
- **Pendiente:** el monitor no revisa el gateway de Azure, porque las apps se apagan cuando no hay pruebas.

## Dónde está el código

Los enlaces abren el archivo en el repositorio.

| Archivo | Qué hay ahí |
|---|---|
| [proxy.ts](../microservicios/gateway/src/proxy.ts) | Crea o respeta el `X-Correlation-Id` y escribe el log del gateway |
| [salud.ts](../microservicios/gateway/src/salud.ts) | Salud agregada del nodo |
| [correlacion.ts](../microservicios/ms-booking/src/comun/correlacion.ts) | `X-Correlation-Id` en cada servicio y línea de log |
| [http.ts](../microservicios/ms-booking/src/comun/http.ts) | Lo reenvía en las llamadas REST |
| [grpc.ts](../microservicios/ms-booking/src/comun/grpc.ts) | Lo reenvía en las llamadas gRPC |
| [outbox.ts](../microservicios/ms-booking/src/comun/outbox.ts) | Lo guarda en cada evento |
| [ApiService.cs](../SocioMobileApp/Services/ApiService.cs) | La app móvil lo manda en cada petición |
| [observabilidad.service.ts](../backend/src/modules/observabilidad/observabilidad.service.ts) | Métricas y objetivos (SLO) de la API de la tienda |
| [keepalive.yml](../.github/workflows/keepalive.yml) | Monitor cada 5 minutos |
| [OBSERVABILIDAD.md](../docs/OBSERVABILIDAD.md) | Documento completo de observabilidad |
