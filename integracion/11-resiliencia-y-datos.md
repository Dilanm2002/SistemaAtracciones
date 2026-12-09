# Resiliencia y datos

![Resiliencia y datos: qué pasa cuando algo falla](img/11-resiliencia-y-datos.svg)

## Qué pasa cuando algo falla

| Falla | Respuesta del sistema | Dónde |
|---|---|---|
| Un servicio no responde | Timeout de 3 s entre servicios → `503 DEPENDENCY_UNAVAILABLE`. Un 4xx del otro servicio (p. ej. `409 OUT_OF_STOCK`) se devuelve tal cual | `ms-booking/src/comun/http.ts` |
| El gateway espera demasiado | Corta y responde 504 a los 3,8 s por defecto, 8 s en Azure (`GATEWAY_TIMEOUT_MS`). Booking tiene su propio circuit breaker de 4 s | `gateway/src/proxy.ts` |
| Falla un paso de la saga | **Compensación** en orden inverso: reembolsa el pago, cancela la orden, libera los cupos | `ms-booking/src/reservas.ts` |
| El cliente reintenta la misma compra | `Idempotency-Key`: misma clave → misma reserva; misma clave con otro cuerpo → 409. La clave vale 24 h | `ms-booking/src/idempotencia.ts` |
| Dos personas compran el último cupo | `SELECT … FOR UPDATE` sobre el turno: la segunda espera y ve que ya no hay cupo | `ms-inventory/src/inventario.ts` |
| Booking no recibe el stock | Se guarda en `sync_stock` y se reintenta 1 vez por minuto, hasta 10 | `ms-inventory/src/stock-booking.ts` |
| Booking no recibe el aviso de check-in | Reintento cada 30 s, hasta 120 (una hora) | `ms-booking/src/aviso-checkin.ts` |
| Un evento interno no se entrega | Outbox: reintenta cada 3 s, hasta 20; el receptor ignora duplicados (`ON CONFLICT DO NOTHING`) | `comun/outbox.ts` (ver [03](03-bus-de-eventos-esb-y-outbox.md)) |

**En la app móvil:**

- La `Idempotency-Key` se conserva cuando el turista reintenta, así el reintento no duplica la reserva.
- Ante un timeout o un 5xx, la app muestra «Reintenta: no se duplicará tu reserva».
- Ante un 409, la app vuelve a cargar los turnos.

## Datos: un esquema por servicio

- Cada microservicio tiene su propio esquema en Supabase: `ms_catalog`, `ms_inventory`, `ms_booking`, `ms_order`,
  `ms_payment`, etc.
- **Ningún servicio lee el esquema de otro.** Si necesita un dato ajeno, lo pide por REST o gRPC, o lo recibe por un evento.
  - Por ejemplo, el catálogo guarda una copia del precio y del promedio de reseñas.
- **Migraciones:** cada servicio tiene sus archivos SQL en `sql/` y los aplica al arrancar.
- **Consistencia:** dentro de un servicio se usan transacciones. Entre servicios no hay transacción distribuida; se usa la
  saga con compensaciones y el outbox, y los datos quedan consistentes al final (consistencia eventual).
- **Copia inicial:** la primera vez, un job copió los datos de la tienda (esquema `public`) a los esquemas de los
  microservicios, con los mismos identificadores.

## Lo que no se implementó

- **Circuit breaker propio:** no hay. Si un servicio cae, cada llamada espera su timeout de 3 s.
- **Reintentos automáticos dentro de la saga:** no hay. Se compensa y el cliente reintenta con la misma `Idempotency-Key`.
- **Réplicas:** cada app corre con 1 réplica, por costo.

## Dónde está el código

Los enlaces abren el archivo en el repositorio.

| Archivo | Qué hay ahí |
|---|---|
| [http.ts](../microservicios/ms-booking/src/comun/http.ts) | Timeout de 3 s y 503 `DEPENDENCY_UNAVAILABLE` |
| [proxy.ts](../microservicios/gateway/src/proxy.ts) | Timeout del gateway |
| [reservas.ts](../microservicios/ms-booking/src/reservas.ts) | Saga y compensaciones |
| [idempotencia.ts](../microservicios/ms-booking/src/idempotencia.ts) | `Idempotency-Key` |
| [inventario.ts](../microservicios/ms-inventory/src/inventario.ts) | `SELECT … FOR UPDATE` de los cupos |
| [stock-booking.ts](../microservicios/ms-inventory/src/stock-booking.ts) | Reintentos del stock a Booking |
| [aviso-checkin.ts](../microservicios/ms-booking/src/aviso-checkin.ts) | Reintentos del check-in a Booking |
| [outbox.ts](../microservicios/ms-booking/src/comun/outbox.ts) | Outbox con reintentos |
| [ms-booking/sql/](../microservicios/ms-booking/sql/) | Migraciones SQL de un servicio (cada uno tiene su carpeta `sql/`) |
| [DetalleViewModel.cs](../SocioMobileApp/ViewModels/DetalleViewModel.cs) | Reintento seguro en la app móvil |
