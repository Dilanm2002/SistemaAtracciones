# 1. Arquitectura desplegada

## Vista general

![Arquitectura desplegada](img/01-arquitectura.svg)

## Componentes

| Componente | Tecnología | Dónde corre | Responsabilidad |
|---|---|---|---|
| API Gateway | NestJS propio | Azure, ingreso externo | Recibe todo, enruta por prefijo, responde salud y errores RFC 7807 |
| BFF web | NestJS | Azure, interno | Arma las respuestas que necesitan la web y la app (une varios servicios) |
| 12 microservicios | NestJS + PostgreSQL | Azure, internos | Un dominio cada uno (catálogo, precios, cupos, reservas, pagos…) |
| API de la tienda | NestJS | Vercel | Inicio de sesión, registro y fotos (`/media/`, con variantes WebP `?w=`) |
| Web | React + Vite | Vercel | Turista y panel de administración |
| App móvil | .NET MAUI 10 | Android | Solo turista |
| Base de datos | Supabase | sa-east-1 | Un esquema por servicio; ningún servicio lee el esquema de otro |

## Microservicios

| Servicio | Dominio |
|---|---|
| ms-location | Ciudades, provincias y destinos |
| ms-catalog | Atracciones, categorías, fichas y búsqueda |
| ms-review | Reseñas y calificaciones |
| ms-pricing | Tarifas por tipo de entrada |
| ms-inventory | Horarios, cupos por turno y fechas bloqueadas (sin sobreventa) |
| ms-coupon | Promociones y acuerdo de paquetes con Booking |
| ms-order | Órdenes de compra |
| ms-booking | Reservas: orquesta la saga, vouchers QR, check-in y feed de eventos |
| ms-payment | Pagos |
| ms-refund | Reembolsos |
| ms-invoicing | Facturación |
| ms-identity | Turistas, compartidos con Booking (`/api/v3/clientes`) |

## Estilos de comunicación

| Tipo | Dónde se usa | Ejemplo |
|---|---|---|
| REST síncrono | Clientes → gateway → servicios; BFF → servicios | `POST /api/v3/reservas` |
| gRPC síncrono | Saga de ms-booking hacia sus pasos internos | `InventarioService/RetenerCupos` |
| SOAP síncrono | Saga de ms-booking hacia ms-invoicing | `EmitirFactura`, `AnularFactura` |
| Eventos asíncronos | Entre servicios, por outbox (ver documento 3) | `STOCK_ACTUALIZADO`, `PRECIO_ACTUALIZADO` |
| Feed de eventos (pull) | Booking lee los eventos de reservas | `GET /api/v3/atracciones/eventos?after=` |
| Push a Booking | Stock y aviso de check-in, con reintentos | `POST {Booking}/api/v3/inventory/stock` |

REST, gRPC y SOAP son llamadas directas: **no pasan por el bus**. Por el bus solo viajan los eventos. Explicación con un
ejemplo en [03-bus-de-eventos-esb-y-outbox.md](03-bus-de-eventos-esb-y-outbox.md#qué-pasa-por-el-bus-y-qué-no).

## Principios que se respetan

1. **Base de datos por servicio:** cada servicio tiene su esquema `ms_*`; otro servicio solo accede por su API.
2. **Una sola entrada pública:** solo el gateway tiene ingreso externo; los demás no se pueden llamar desde internet.
3. **Contrato primero:** las rutas de Booking siguen el OpenAPI v3 al pie de la letra (documento 4).
4. **Sin sobreventa:** ms-inventory bloquea la fila del turno dentro de una transacción antes de descontar cupos.
5. **Trazabilidad:** cada petición lleva `X-Correlation-Id`, que viaja por todos los servicios y sus eventos.

## Diseño vs. implementado

El documento de diseño `docs/ARQUITECTURA-MICROSERVICIOS.md` (pizarra del 19-oct) proponía RabbitMQ, GraphQL y
OpenTelemetry. Lo desplegado difiere así:

| Diseño | Implementado |
|---|---|
| Event Bus RabbitMQ | Outbox + CloudEvents por REST, sin broker (documento 3) |
| GraphQL para la UI | BFF por REST (`/bff/v1`) |
| OpenTelemetry, Jaeger y Grafana | `X-Correlation-Id` + Azure Log Analytics |
| Gateway con JWT y límite de peticiones | Gateway enruta; el JWT y la `X-API-Key` los valida cada servicio |
| Saga de compra | Implementada en ms-booking, con compensaciones |

## Preguntas frecuentes sobre la arquitectura

### Decisiones de diseño

**1. ¿Por qué microservicios y no un monolito?**
- Booking pidió servicios separados.
- Cada servicio se despliega y falla por separado.
- El monolito sigue vivo para login, registro y fotos.

**2. ¿Cómo se dividieron los servicios?**
- Por capacidad de negocio: catálogo, cupos, tarifas, órdenes, pagos, reservas, etc.
- Cada servicio es dueño de sus datos.

**3. ¿Por qué una sola base, pero un esquema por servicio?**
- Por costo: un solo proyecto gratuito de Supabase.
- Ningún servicio lee el esquema de otro; si necesita un dato ajeno, lo pide por REST o gRPC.
- Si hiciera falta, cada esquema se podría mover a su propia base sin cambiar el código.

**4. ¿Por qué no RabbitMQ?** Se usa el patrón **Transactional Outbox**:
- El evento se guarda en la misma transacción que el dato, así no se pierde.
- No hay un servidor más que pagar y mantener.
- La migración a RabbitMQ está descrita en [03-bus-de-eventos-esb-y-outbox.md](03-bus-de-eventos-esb-y-outbox.md).

**5. ¿Hay un ESB?** No como producto. Sus funciones están repartidas:
- el gateway enruta;
- el BFF transforma los datos;
- la saga orquesta la compra;
- el outbox entrega los eventos.

### Comunicación

**6. ¿Cuándo REST, cuándo gRPC y cuándo eventos?**
- **REST:** clientes y Booking.
- **gRPC:** llamadas internas rápidas de la saga (pricing, inventory, order y booking).
- **Eventos:** avisos que no necesitan respuesta inmediata (stock, precio y reseña).

**7. ¿Qué es el BFF y por qué existe?**
- Arma los datos como los necesitan la web y la app, para que el cliente no haga muchas llamadas.
- Booking no pasa por el BFF: usa `/api/v3` directamente.

**8. ¿Qué pasa si el gateway se cae?** Es un punto único de falla. Hoy corre con 1 réplica, por costo; en producción tendría
2 o más.

### Consistencia y fallas

**9. ¿Cómo se garantiza que una reserva no quede a medias?** Con una **saga orquestada** en ms-booking. Si falla un paso, se
compensa en orden inverso: se reembolsa el pago, se cancela la orden y se liberan los cupos.

**10. ¿Saga orquestada o coreografiada? ¿Por qué?** Orquestada. Es más fácil de seguir y depurar, y Booking necesita una
respuesta inmediata con la reserva confirmada.

**11. ¿Cómo se evita vender dos veces el último cupo?** Con `SELECT … FOR UPDATE` en ms-inventory.

**12. ¿Qué pasa si Booking reintenta la misma compra?** Con la misma `Idempotency-Key` recibe la misma reserva. Con la misma
clave y otro cuerpo, recibe 409.

**13. ¿Consistencia fuerte o eventual?** Fuerte dentro de cada servicio y eventual entre servicios. Por ejemplo, el precio que
guarda el catálogo se actualiza por evento.

### Seguridad, operación y evolución

**14. ¿Cómo se autentica cada cliente?**
- Turista y panel: JWT.
- Booking: `X-API-Key`.
- Entre servicios: `X-Servicio-Token`.

Detalle en [07-seguridad.md](07-seguridad.md).

**15. ¿Cómo se sigue un error entre 7 servicios?**
- Con `X-Correlation-Id`: el mismo id viaja por todos y aparece en cada línea de log.
- Con la salud agregada en `/api/v3/health`.

Detalle en [09-observabilidad.md](09-observabilidad.md).

**16. ¿Cómo se versiona la API sin romper a Booking?** v2 y v3 conviven. Solo se agregan campos, nunca se quitan.

**17. ¿Qué se mejoraría?**
- Límite de peticiones en el gateway (OWASP API4).
- Circuit breaker.
- Más de una réplica.
- RabbitMQ si crece el volumen.
- Monitor del gateway de Azure.

## Dónde está el código

Los enlaces abren el archivo en el repositorio.

| Archivo | Qué hay ahí |
|---|---|
| [gateway/src/](../microservicios/gateway/src/) | API Gateway (única entrada pública) |
| [bff-web/src/](../microservicios/bff-web/src/) | BFF de la web y la app |
| [ms-catalog/src/](../microservicios/ms-catalog/src/) | Atracciones |
| [ms-location/src/](../microservicios/ms-location/src/) | Ciudades |
| [ms-review/src/](../microservicios/ms-review/src/) | Reseñas |
| [ms-pricing/src/](../microservicios/ms-pricing/src/) | Tarifas |
| [ms-inventory/src/](../microservicios/ms-inventory/src/) | Cupos sin sobreventa |
| [ms-coupon/src/](../microservicios/ms-coupon/src/) | Promociones |
| [ms-order/src/](../microservicios/ms-order/src/) | Órdenes |
| [ms-booking/src/](../microservicios/ms-booking/src/) | Reservas y saga |
| [ms-payment/src/](../microservicios/ms-payment/src/) | Pagos |
| [ms-refund/src/](../microservicios/ms-refund/src/) | Reembolsos |
| [ms-invoicing/src/](../microservicios/ms-invoicing/src/) | Facturación |
| [ms-identity/src/](../microservicios/ms-identity/src/) | Turistas |
| [outbox.ts](../microservicios/ms-booking/src/comun/outbox.ts) | Bus de eventos (patrón Outbox): cada servicio tiene una copia en `src/comun/outbox.ts`. Explicado en [03-bus-de-eventos-esb-y-outbox.md](03-bus-de-eventos-esb-y-outbox.md) |
| [proto/](../microservicios/proto/) | Contratos gRPC entre servicios |
| [docker-compose.yml](../microservicios/docker-compose.yml) | Bases de datos locales para desarrollo y pruebas |
| [backend/src/](../backend/src/) | API de la tienda (login, registro, fotos) en Vercel |
| [frontend/src/](../frontend/src/) | Web React |
| [SocioMobileApp/](../SocioMobileApp/) | App móvil .NET MAUI |
| [desplegar.sh](../deploy/azure/desplegar.sh) | Despliegue en Azure |
| [ARQUITECTURA-MICROSERVICIOS.md](../docs/ARQUITECTURA-MICROSERVICIOS.md) | Documento de arquitectura completo |
