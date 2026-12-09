# 4. Contratos

![Contratos entre Booking Central y Descubre EC](img/04-contratos.svg)

Un contrato dice qué rutas o mensajes existen, qué datos llevan y qué se responde. En esta integración hay **dos
dueños**: Booking define cómo le habla cada tienda socia, y Descubre EC define cómo se hablan sus propios servicios.

## Contratos de Booking (los implementa Descubre EC)

| Archivo | Tipo | Versión | Qué define |
|---|---|---|---|
| [`booking-atracciones-openapi-v3.yaml`](contratos/booking/booking-atracciones-openapi-v3.yaml) | OpenAPI (REST) | 3.0.0, vigente | Las rutas que Booking llama en cada tienda |
| [`booking-atracciones-openapi-v2.yaml`](contratos/booking/booking-atracciones-openapi-v2.yaml) | OpenAPI (REST) | 2.0.0 | Versión anterior; `/api/v2` sigue respondiendo |
| [`inventory.proto`](contratos/booking/inventory.proto) | Protocol Buffers (gRPC) | v3 | Cómo la tienda envía su stock a Booking |
| [`GUIA_INTEGRACION_SOCIOS.md`](contratos/booking/GUIA_INTEGRACION_SOCIOS.md) | Guía | — | Reglas de integración: asimetría REST/gRPC, payloads, check-in, promociones |

### Rutas del contrato v3 (Booking → Descubre EC)

| Método y ruta (base `/api/v3`) | Para qué | Servicio que la atiende |
|---|---|---|
| `GET /atracciones/categorias/arbol` y `GET /atracciones/categorias` | Taxonomía de categorías | ms-catalog |
| `POST /atracciones/search` y `GET /atracciones` | Buscar y listar con paginación | ms-catalog |
| `GET /atracciones/{id}` | Ficha completa | ms-catalog |
| `GET /atracciones/{id}/disponibilidad?fecha=` | Turnos y cupos de un día | ms-inventory |
| `POST /atracciones/reservas` (y `POST /reservas` de la guía) | Comprar (201 confirmada o 409 `OUT_OF_STOCK`) | ms-booking |
| `GET /atracciones/reservas/{id}` | Consultar una reserva | ms-booking |
| `POST /atracciones/reservas/{id}/cancel` | Cancelar (reembolso 100 % con 24 h o más; si no, 409) | ms-booking |
| `POST /atracciones/reservas/{id}/checkin` | Check-in en el punto de encuentro | ms-booking |
| `GET /atracciones/promociones/contrato` | Acuerdo de promociones y paquetes | ms-coupon |
| `GET /atracciones/eventos?after=` | Feed de eventos de reservas | ms-booking |
| `GET /atracciones/health` (y `/health`) | Salud del nodo | Gateway |

Las rutas de reservas, eventos y promociones exigen `X-API-Key` (sin ella responden 401); el catálogo, la disponibilidad
y la salud son de lectura pública. Las que crean o cancelan usan además `Idempotency-Key`.

### gRPC de stock (Descubre EC → Booking)

`inventory.InventoryStockService` define tres RPC: `PushStockUpdate` (obligatorio: cupos de un turno después de cada
cambio), `StreamInventoryChanges` (ráfagas) y `GetSlotAvailability` (consulta de sincronización). Booking también
ofrece el mismo envío por REST (`POST {Booking}/api/v3/inventory/stock`), que es el canal configurado hoy; el gRPC se
activa con `BOOKING_STOCK_CANAL=grpc`.

## Contratos de Descubre EC

| Archivo | Tipo | Qué define |
|---|---|---|
| [`eventos-asyncapi.yaml`](contratos/descubre-ec/eventos-asyncapi.yaml) | AsyncAPI 1.0.0 | Eventos de dominio: reserva creada, confirmada, cancelada y con check-in; pago aprobado y reembolsado; atracción publicada, actualizada y retirada; stock actualizado |
| [`stock-actualizado.schema.json`](contratos/descubre-ec/stock-actualizado.schema.json) | JSON Schema | Forma exacta del evento de stock |
| [`ms-booking-openapi.yaml`](contratos/descubre-ec/ms-booking-openapi.yaml) | OpenAPI | API del servicio de reservas |
| [`proto/inventario.proto`](contratos/descubre-ec/proto/inventario.proto) | gRPC interno | `RetenerCupos`, `LiberarCupos`, `ObtenerTurno` |
| [`proto/orden.proto`](contratos/descubre-ec/proto/orden.proto) | gRPC interno | `CrearOrden`, `CambiarEstado`, `ObtenerOrden` |
| [`proto/pricing.proto`](contratos/descubre-ec/proto/pricing.proto) | gRPC interno | `ObtenerTarifas` |
| [`proto/reserva.proto`](contratos/descubre-ec/proto/reserva.proto) | gRPC interno | `ObtenerReserva` |

Los gRPC internos los usa la saga de ms-booking para hablar con ms-inventory (puerto 50045), ms-order (50047) y
ms-pricing (50044) dentro de Azure; nunca salen a internet.

## Cómo se mantiene la compatibilidad

1. **Contrato primero (schema-first):** se recibió el YAML de Booking y el código se escribió para cumplirlo; los
   nombres de campos, enums y códigos de estado son los del contrato.
2. **Versiones en paralelo:** `/api/v2` y `/api/v3` conviven; v3 se agregó encima sin romper v2.
3. **Tolerante al recibir, estricto al responder:** se aceptan las variantes de payload de v2, v3 y la guía; se
   responde siempre con la forma canónica de v3.
4. **Solo cambios aditivos:** los campos nuevos que pidió v3 se agregaron como opcionales, con migraciones SQL.
5. **Pruebas:** `microservicios/scripts/prueba-humo.js` recorre las rutas del contrato a través del gateway después de
   cada despliegue; en el monolito, `contract-coverage.spec.ts` compara el OpenAPI con las rutas reales en el CI.

## Otros contratos del repositorio (no copiados aquí)

| Archivo | Nota |
|---|---|
| `backend/contracts/atracciones-openapi.yaml` | Contrato v1 original del monolito |
| `backend/contracts/atracciones.graphql` y `atracciones.proto` | Diseños preliminares, no desplegados |
| `docs/microservicios/eventos/atracciones-eventos.asyncapi.yaml` | Diseño del bus con RabbitMQ (no implementado, ver documento 3) |
| `docs/microservicios/servicios/*/openapi.yaml` | Diseño por servicio de la pizarra (nombres distintos a los desplegados) |

## Dónde está el código

Los enlaces abren el archivo en el repositorio.

| Archivo | Qué hay ahí |
|---|---|
| [booking/](contratos/booking/) | Copias de los contratos de Booking |
| [descubre-ec/](contratos/descubre-ec/) | Copias de nuestros contratos |
| [booking-atracciones-v3.yaml](../microservicios/ms-booking/contract/booking-atracciones-v3.yaml) | Original del OpenAPI v3 de Booking |
| [proto/](../microservicios/proto/) | Originales de los `.proto` |
| [contracts/](../backend/contracts/) | Contratos de la API de la tienda (OpenAPI, GraphQL, AsyncAPI, proto) |
| [contract-coverage.spec.ts](../backend/src/contract-coverage.spec.ts) | Prueba que el código cumple el contrato |
| [prueba-humo.js](../microservicios/scripts/prueba-humo.js) | Prueba del contrato v3 contra la nube |
| [rutas.ts](../microservicios/gateway/src/rutas.ts) | Rutas `/api/v3` que expone el contrato |
