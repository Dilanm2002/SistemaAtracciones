# 1. Arquitectura desplegada

## Vista general

```mermaid
flowchart LR
  subgraph Clientes
    WEB[Web React<br/>Vercel]
    APP[App móvil<br/>.NET MAUI]
    BK[Booking Central]
  end
  AUTH[API de la tienda<br/>login, registro, fotos<br/>Vercel]
  subgraph Azure Container Apps
    GW[API Gateway<br/>única entrada pública]
    BFF[BFF web]
    subgraph Microservicios internos
      CAT[ms-catalog]
      LOC[ms-location]
      REV[ms-review]
      PRI[ms-pricing]
      INV[ms-inventory]
      COU[ms-coupon]
      ORD[ms-order]
      BOO[ms-booking<br/>orquesta la saga]
      PAY[ms-payment]
      REF[ms-refund]
      FAC[ms-invoicing]
      IDE[ms-identity]
    end
  end
  DB[(Supabase PostgreSQL<br/>un esquema ms_* por servicio)]

  WEB -->|/bff/v1| GW
  APP -->|/bff/v1 + token del turista| GW
  BK -->|/api/v3 + X-API-Key| GW
  WEB --> AUTH
  APP --> AUTH
  GW --> BFF
  GW --> CAT & INV & BOO & COU & IDE
  BFF --> CAT & PRI & INV & BOO & REV & IDE
  BOO -->|gRPC| INV & ORD & PRI
  INV -.->|stock REST| BK
  BOO -.->|aviso de check-in REST| BK
  CAT & INV & BOO & PRI & REV --> DB
```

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
