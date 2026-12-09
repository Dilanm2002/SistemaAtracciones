# 2. API Gateway y BFF

![Cómo enruta el API Gateway](img/02-gateway.svg)

## Qué es cada uno

| Pieza | Patrón | Para quién | Qué hace |
|---|---|---|---|
| **API Gateway** | Gateway / proxy inverso | Todos | Única puerta de entrada: recibe la petición, decide a qué servicio va y la reenvía tal cual |
| **BFF web** | *Backend for Frontend* + *Aggregator* | Web y app móvil | Une varios servicios en una sola respuesta con la forma que necesita la pantalla |

Booking **no** usa el BFF: llama a `/api/v3`, que el gateway reparte directamente a cada microservicio según el contrato.

## Dónde está el código

| Archivo | Contenido |
|---|---|
| [rutas.ts](../microservicios/gateway/src/rutas.ts) | Tabla de ruteo: qué prefijo va a qué servicio |
| [proxy.ts](../microservicios/gateway/src/proxy.ts) | Reenvío de la petición (cuerpo y cabeceras `X-API-Key`, `Idempotency-Key`, `X-Correlation-Id`) |
| [salud.ts](../microservicios/gateway/src/salud.ts) | `GET /api/v3/health`: consulta a los 12 servicios y responde UP o DOWN con la latencia de cada uno |
| [app.ts](../microservicios/gateway/src/app.ts) | Arranque, CORS y manejo de errores |
| [web.ts](../microservicios/bff-web/src/web.ts) | Rutas del BFF (`/bff/v1/atracciones`, reservas, reseñas, `turistas/mi-cuenta`) |
| [mapper.ts](../microservicios/bff-web/src/mapper.ts) | Traducción entre el formato de la web y el de cada microservicio |

## Tabla de ruteo del gateway

| Ruta que llega | Servicio destino |
|---|---|
| `GET /api/v3/health` | El propio gateway (salud de todo el nodo) |
| `GET /api/v3/atracciones` (listado), `POST /api/v3/atracciones/search`, ficha por id o slug, categorías | ms-catalog |
| `GET /api/v3/atracciones/{id}/disponibilidad?fecha=` | ms-inventory |
| `/api/v3/reservas`, `/api/v3/atracciones/reservas…`, vouchers, `/api/v3/atracciones/eventos` | ms-booking (orquesta la saga) |
| `/api/v3/atracciones/promociones…` | ms-coupon |
| `POST /api/v3/clientes` (contrato v3.1) | ms-identity |
| `/api/v1/calendario/*.ics` | ms-booking (enlace de calendario del voucher) |
| `/bff/v1/…` | BFF web, que la convierte en `/api/v1/…` |
| `/ms/<servicio>/v1/…` | API propia de cada servicio (equipo y panel), nunca las rutas `/internal/` |
| Cualquier otra | **404 RFC 7807**: «La ruta … no es parte del contrato de este nodo» |

Las mismas reglas valen para `/api/v2`, que se mantiene por compatibilidad.

## Seguridad en la entrada

| Control | Dónde se aplica |
|---|---|
| Solo el gateway es público | Configuración de ingreso de Azure Container Apps |
| `X-API-Key` de Booking | La valida cada servicio que atiende rutas de Booking (el gateway la reenvía) |
| JWT del turista o del personal | Lo valida el BFF y cada servicio (`JwtGuard` y roles `ADMIN`, `OPERADOR`, `CLIENTE`) |
| Llamadas entre servicios | Cabecera `x-servicio-token` con un secreto compartido; las rutas `/internal/` no se publican |
| Idempotencia | `Idempotency-Key` en reservas y cancelaciones; repetir la misma llave devuelve el mismo resultado |
| CORS y CSP | El gateway habilita CORS y expone `X-Correlation-Id`; la web solo puede llamar al gateway declarado en su CSP (`vercel.json`) |

## Errores (RFC 7807)

Todos los errores salen con el mismo formato, por ejemplo:

```json
{
  "type": "https://descubre-ec.com/errores/not-found",
  "title": "Servicio no disponible",
  "status": 404,
  "detail": "La ruta POST /api/v3/search no es parte del contrato de este nodo.",
  "code": "NOT_FOUND",
  "correlation_id": "af74400c-…",
  "timestamp": "2026-11-30T…"
}
```

## El BFF por dentro

Ejemplo, crear una atracción desde el panel (`POST /bff/v1/atracciones`):

1. Valida que quien llama sea personal (administrador u operador) y que el nombre no exista.
2. Crea la atracción como **borrador** en ms-catalog.
3. Guarda las tarifas en ms-pricing y los horarios con su cupo en ms-inventory.
4. Si un paso falla, **borra la atracción** para no dejarla a medias (compensación).
5. Si la creó un administrador, la **publica**; si la creó una empresa, queda pendiente de aprobación.

Así se crearon las atracciones de prueba pedidas por Booking: «APK Descubre EC» y «Mobil Descubre EC», con 30 cupos
por salida.

## Por qué un gateway propio y no Kong o Apigee

| Criterio | Gateway propio (NestJS) |
|---|---|
| Ruteo por contrato | La tabla reproduce el contrato v3 y rechaza lo demás con 404 |
| Costo | Un Container App más, sin licencias |
| Salud agregada | `/health` con el estado de cada dependencia, como pide Booking |
| Lo que falta frente a Kong | Límite de peticiones y caché centralizados (pendientes del registro del Reto 2) |
