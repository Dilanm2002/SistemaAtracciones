# 5. Integración con Booking Central

## Asimetría de la integración (guía de socios §1)

| Dirección | Canal | Qué viaja |
|---|---|---|
| Booking → Descubre EC | REST (`/api/v3`, `X-API-Key`) | Catálogo, disponibilidad, compras, cancelaciones, check-in, eventos, promociones |
| Descubre EC → Booking | REST (o gRPC `inventory.proto`) | Stock de cada turno después de cada cambio |
| Descubre EC → Booking | REST (contrato v3.1) | Aviso de que el turista hizo check-in |
| Booking → Descubre EC | REST `POST /api/v3/clientes` (v3.1) | Turistas de Booking, guardados en ms-identity |

## Flujo 1: catálogo y disponibilidad

```mermaid
sequenceDiagram
  Booking->>Gateway: GET /api/v3/atracciones?limit=…
  Gateway->>ms-catalog: misma ruta
  ms-catalog-->>Booking: data + metadata (paginación)
  Booking->>Gateway: GET /api/v3/atracciones/{id}/disponibilidad?fecha=AAAA-MM-DD
  Gateway->>ms-inventory: misma ruta
  ms-inventory-->>Booking: time_slots con cupos_totales y cupos_disponibles
```

## Flujo 2: compra (saga orquestada por ms-booking)

```mermaid
sequenceDiagram
  Booking->>ms-booking: POST /api/v3/atracciones/reservas (X-API-Key, Idempotency-Key)
  ms-booking->>ms-catalog: atracción y punto de encuentro
  ms-booking->>ms-pricing: tarifas (gRPC)
  ms-booking->>ms-inventory: RetenerCupos (gRPC, bloquea la fila del turno)
  ms-booking->>ms-order: CrearOrden (gRPC)
  ms-booking->>ms-payment: registrar pago
  ms-booking->>ms-booking: guardar reserva y código DEC-XXXXXX
  ms-booking->>ms-invoicing: factura
  ms-booking-->>Booking: 201 reserva confirmada (o 409 OUT_OF_STOCK)
  ms-inventory-->>Booking: stock actualizado del turno (REST, después)
```

**Compensaciones:** si un paso falla, se deshacen los anteriores en orden inverso: se reembolsa o rechaza el pago, se
cancela la orden y se liberan los cupos. Cada compensación que falla queda en el registro con el identificador de la
reserva. Repetir la misma `Idempotency-Key` devuelve la misma reserva, sin cobrar dos veces.

**Respuestas del contrato:** 201 con la reserva confirmada, o 409 `OUT_OF_STOCK` cuando no alcanzan los cupos, que
activa la compensación del lado de Booking.

## Flujo 3: cancelación

| Quién cancela | Regla |
|---|---|
| Turista (web, app o Booking) | Reembolso del 100 % si faltan 24 h o más; si no, 409 |
| Administrador o la compensación de la saga | Siempre se permite |

La cancelación es idempotente: cancelar una reserva ya cancelada devuelve la misma reserva. Los cupos vuelven al turno y
se envía el stock nuevo a Booking.

## Flujo 4: check-in

1. El operador registra la llegada en el punto de encuentro (`POST …/reservas/{id}/checkin`) con los asistentes reales.
2. La llegada se guarda primero; después ms-booking avisa a Booking por REST.
3. Si Booking no responde, el aviso se reintenta cada 30 s durante una hora (120 intentos) sin afectar al guía.
4. No hay reembolso por los ausentes; si llegan más personas de las reservadas, el excedente es una reserva nueva.

## Envío de stock a Booking

| Característica | Implementación (`ms-inventory/src/stock-booking.ts`) |
|---|---|
| Cuándo | Después de confirmar cada cambio de cupos; nunca retrasa ni hace fallar la reserva |
| Canal | REST `POST {Booking}/api/v3/inventory/stock` por defecto; gRPC `PushStockUpdate` con `BOOKING_STOCK_CANAL=grpc` |
| Registro | Cada envío queda en la tabla `sync_stock` |
| Reintentos | Hasta 10, cada minuto; si llega un valor más nuevo del mismo turno, el anterior se descarta |
| Seguridad | A Booking no se le envía el token interno entre servicios |

## Atracciones de prueba pedidas por Booking

| Atracción | Fecha | Capacidad | Horarios | Identificador |
|---|---|---|---|---|
| APK Descubre EC | 30-nov-2026 | 30 por salida | 09:00 y 14:00 | `90d5211d-a283-42ca-91dd-2800ec40e98b` |
| Mobil Descubre EC | 3-dic-2026 | 30 por salida | 09:00 y 14:00 | `4403b503-2df3-4e04-8f02-be11201e61c4` |

Verificadas con `GET /api/v3/atracciones/{id}` (200) y su disponibilidad (30 de 30 cupos por turno).

## Cómo probar el nodo

```bash
G=https://descubre-gateway.lemonrock-d96f5081.chilecentral.azurecontainerapps.io/api/v3
curl $G/health
curl "$G/atracciones?limit=100"
curl "$G/atracciones/90d5211d-a283-42ca-91dd-2800ec40e98b/disponibilidad?fecha=2026-12-15"
```

Prueba completa después de un despliegue: `node microservicios/scripts/prueba-humo.js` con `GATEWAY_URL` y
`BOOKING_API_KEY` definidas.

## Historial de la integración

| Fecha | Hito |
|---|---|
| 24-oct-2026 | Booking entrega el contrato v2; se implementa |
| 27-oct-2026 | Contrato v3, guía de socios y `inventory.proto` |
| 28-oct-2026 | Primeros microservicios y gateway desplegados en Azure |
| 4-nov-2026 | Los 12 microservicios atienden a Booking; la web pasa al BFF |
| 11-nov-2026 | Defensa con Booking (versión 3.0.0) |
| 28-nov-2026 | Redespliegue en una cuenta nueva de Azure; URL nueva del gateway |
| 30-nov y 3-dic | Atracciones de prueba APK y Mobil para la app móvil |
