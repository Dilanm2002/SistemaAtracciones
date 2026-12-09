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
| Eventos asíncronos | Entre servicios, por outbox (ver documento 3) | `STOCK_ACTUALIZADO`, `PRECIO_ACTUALIZADO` |
| Feed de eventos (pull) | Booking lee los eventos de reservas | `GET /api/v3/atracciones/eventos?after=` |
| Push a Booking | Stock y aviso de check-in, con reintentos | `POST {Booking}/api/v3/inventory/stock` |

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
| [proto/](../microservicios/proto/) | Contratos gRPC entre servicios |
| [docker-compose.yml](../microservicios/docker-compose.yml) | Bases de datos locales para desarrollo y pruebas |
| [backend/src/](../backend/src/) | API de la tienda (login, registro, fotos) en Vercel |
| [frontend/src/](../frontend/src/) | Web React |
| [SocioMobileApp/](../SocioMobileApp/) | App móvil .NET MAUI |
| [desplegar.sh](../deploy/azure/desplegar.sh) | Despliegue en Azure |
| [ARQUITECTURA-MICROSERVICIOS.md](../docs/ARQUITECTURA-MICROSERVICIOS.md) | Documento de arquitectura completo |
