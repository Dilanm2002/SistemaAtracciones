# 3. Bus de datos, ESB y el patrón Outbox (en lugar de RabbitMQ)

![Bus de eventos con el patrón Outbox](img/03-outbox.svg)

## Conceptos

| Término | Qué es | En Descubre EC |
|---|---|---|
| **ESB** (*Enterprise Service Bus*) | Columna de integración de SOA: enruta, transforma, protege y transporta mensajes entre sistemas | Repartido en dos piezas: el **API Gateway** (entrada síncrona) y el **outbox** (mensajería asíncrona) |
| **Bus de eventos / bus de datos** | Canal donde un servicio publica «algo pasó» y otros reaccionan sin que el emisor espere | Eventos CloudEvents entregados por el outbox |
| **Broker** (RabbitMQ, Kafka) | Servidor intermedio que guarda las colas | **No hay broker**: cada emisor entrega a sus destinos |
| **Transactional Outbox** | Guardar el evento en la misma transacción que el cambio y enviarlo después | Tabla `evento` en el esquema de cada emisor |
| **Inbox / consumidor idempotente** | Recordar qué eventos ya se procesaron para no repetirlos | Tabla `evento_recibido` en ms-catalog |

Se evita el antipatrón del ESB «inteligente»: las reglas del negocio viven en los servicios (*smart endpoints, dumb
pipes*); el canal solo transporta.

## Por qué no se usó RabbitMQ

1. **Costo y operación:** un broker es una pieza más que desplegar, asegurar y vigilar en Azure; el proyecto ya
   consumía el crédito con 14 apps.
2. **La garantía importante la da el outbox, no el broker:** aunque hubiera RabbitMQ, haría falta el outbox para no
   perder un evento si el servicio se cae entre guardar el cambio y publicar.
3. **Pocos flujos asíncronos:** hoy hay tres emisores y dos consumidores; una lista de destinos por variable de entorno
   alcanza.
4. **El contrato con Booking no lo pide:** Booking recibe stock y avisos por REST/gRPC y lee un feed por REST.

## Cómo funciona el outbox

```text
ms-inventory reserva cupos
  └─ en la MISMA transacción: INSERT en ms_inventory.evento        ← «publicar en la cola»
Cada 3 s el despachador (src/comun/outbox.ts):
  ├─ toma hasta 50 eventos sin evt_enviado_en, en orden de secuencia
  ├─ los envía como CloudEvents 1.0: POST /api/v1/internal/eventos de cada destino
  │    cabeceras: x-servicio-token, x-correlation-id · tiempo máximo 3 s
  ├─ si todos responden bien → marca evt_enviado_en                ← «ack»
  └─ si uno falla → suma evt_intentos y guarda evt_ultimo_error, y se detiene
                    (no adelanta eventos posteriores: se conserva el orden)
Después de 20 intentos el evento queda detenido                    ← equivale a una DLQ
Reencolar: evt_intentos = 0 (en ms-review, ruta de administrador …/eventos/reintentar)
```

Sobre de cada evento (CloudEvents 1.0):

```json
{
  "specversion": "1.0",
  "event_id": "1234",
  "event_type": "STOCK_ACTUALIZADO",
  "source": "/api/v1/ms-inventory",
  "correlation_id": "af74400c-…",
  "timestamp": "2026-12-03T14:00:00.000Z",
  "data": { "...": "..." }
}
```

## Quién publica y quién consume (configuración de Azure)

| Emisor | Su cola (outbox) | Evento | Consumidor |
|---|---|---|---|
| ms-inventory | `ms_inventory.evento` | `STOCK_ACTUALIZADO` | ms-booking |
| ms-pricing | `ms_pricing.evento` | `PRECIO_ACTUALIZADO` | ms-catalog |
| ms-review | `ms_review.evento` | `RESENA_PUBLICADA` | ms-catalog |

Los destinos se configuran con la variable `EVENTOS_DESTINOS` de cada emisor (script `deploy/azure/desplegar.sh`).
ms-catalog registra cada `event_id` en `evento_recibido` con `ON CONFLICT DO NOTHING`: si el mismo evento llega dos
veces, la segunda se ignora.

Además, ms-booking guarda en `ms_booking.evento` el **feed de reservas** que Booking lee con
`GET /api/v3/atracciones/eventos?after=<n>&limit=50` (con su `X-API-Key`), como si leyera una cola desde una posición.

## Equivalencias con RabbitMQ

| RabbitMQ | Descubre EC |
|---|---|
| Publicar en el exchange | `INSERT` en `evento` dentro de la transacción |
| Cola por consumidor | Lista de destinos `EVENTOS_DESTINOS` |
| Consumir y confirmar (*ack*) | El destino responde 2xx y se marca `evt_enviado_en` |
| Reintentos | `evt_intentos`, hasta 20 |
| Dead Letter Queue | Eventos con 20 intentos fallidos |
| Mensaje persistente | La fila en PostgreSQL |
| Panel de administración | Supabase (Table Editor o SQL) |

Consultas para ver la cola en Supabase (cambiar el esquema según el emisor):

```sql
-- Pendientes
SELECT evt_id, evt_tipo, evt_creado_en, evt_intentos, evt_ultimo_error
FROM ms_inventory.evento WHERE evt_enviado_en IS NULL ORDER BY evt_secuencia;

-- Detenidos (equivalente a la DLQ)
SELECT evt_id, evt_tipo, evt_ultimo_error
FROM ms_inventory.evento WHERE evt_enviado_en IS NULL AND evt_intentos >= 20;
```

## Ventajas y límites del enfoque

| Ventaja | Límite |
|---|---|
| Ningún evento se pierde ni se emite uno falso (misma transacción) | El emisor debe conocer la URL de cada consumidor |
| Orden garantizado por emisor | Si un consumidor está caído, detiene la entrega a los demás de ese emisor |
| Sin piezas extra que pagar ni mantener | Sin panel de colas propio ni métricas de broker |
| Trazable con `correlation_id` | El sondeo cada 3 s agrega hasta 3 s de demora |

## Cómo se migraría a RabbitMQ sin tocar el contrato con Booking

1. **Infraestructura:** `rabbitmq:3.13-management` en el `docker-compose.yml` local; en la nube, CloudAMQP (administrado,
   con TLS) o un Container App con disco persistente. Azure Service Bus no sirve tal cual (AMQP 1.0, otra librería).
2. **Topología:** exchange `topic` duradero `atracciones.eventos`, *routing key* = tipo de evento; colas *quorum*
   `ms-booking.eventos` y `ms-catalog.eventos`; *dead-letter exchange* `atracciones.eventos.dlx` con una `.dlq` por cola.
3. **Emisores:** se **conserva el outbox**; solo cambia el envío: publicar con *publisher confirms* y marcar
   `evt_enviado_en` cuando el broker confirma. Desaparece `EVENTOS_DESTINOS`.
4. **Consumidores:** `@nestjs/microservices` (transporte RMQ) reutilizando la lógica de `/internal/eventos`; *ack*
   después de guardar; idempotencia con `evento_recibido` (agregarla en ms-booking).
5. **Migración sin corte:** variable `EVENTOS_CANAL=rest|rabbit`; primero se despliegan los consumidores (escuchan las
   dos vías), después los emisores; se retira REST cuando todo funcione unos días.
6. **Seguridad:** un usuario por servicio con permisos mínimos, `amqps://` (TLS) y credenciales como secretos de Azure.
7. **Contrato:** agregar los *bindings* AMQP al AsyncAPI.

**No cambia:** el contrato v3 con Booking, el stock y el aviso de check-in hacia Booking (siguen por REST según el
contrato) ni el feed `/eventos`.

## Dónde está el código

Los enlaces abren el archivo en el repositorio.

| Archivo | Qué hay ahí |
|---|---|
| [outbox.ts](../microservicios/ms-booking/src/comun/outbox.ts) | Outbox y despachador (cada servicio tiene una copia en `src/comun/outbox.ts`) |
| [002_pilares_y_outbox.sql](../microservicios/ms-review/sql/002_pilares_y_outbox.sql) | Tabla `evento` del outbox (ejemplo de ms-review) |
| [resenas.ts](../microservicios/ms-review/src/resenas.ts) | Publica `RESENA_PUBLICADA` y la ruta para reencolar eventos |
| [inventario.ts](../microservicios/ms-inventory/src/inventario.ts) | Publica `STOCK_ACTUALIZADO` |
| [catalogo.service.ts](../microservicios/ms-catalog/src/catalogo.service.ts) | Recibe eventos y descarta duplicados (`evento_recibido`) |
| [eventos.ts](../microservicios/ms-booking/src/eventos.ts) | Recibe `STOCK_ACTUALIZADO` y arma el feed que lee Booking |
| [controladores.ts](../microservicios/ms-catalog/src/controladores.ts) | Ruta `POST /api/v1/internal/eventos` del catálogo |
| [desplegar.sh](../deploy/azure/desplegar.sh) | Quién publica a quién (`EVENTOS_DESTINOS`) |
