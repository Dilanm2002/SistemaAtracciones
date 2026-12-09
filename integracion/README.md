# Integración de Descubre EC — lo importante en un solo lugar

![Arquitectura desplegada de Descubre EC](img/01-arquitectura.svg)

Esta carpeta reúne lo esencial de la integración de **Descubre EC** (sistema de reservas de atracciones turísticas del
Ecuador) con **Booking Central** (plataforma integradora del curso): la arquitectura desplegada, el API Gateway, el bus de
eventos, los contratos propios y los de Booking, y la migración a la app móvil. También explica la seguridad, las pruebas,
la observabilidad, el despliegue y la resiliencia.

> Todo lo que se describe aquí está **implementado y desplegado**, salvo donde se indica «diseño» o «no implementado».
> Los contratos de `contratos/` son **copias** del 8-dic-2026; los originales siguen en `backend/contracts/`,
> `microservicios/proto/` y `microservicios/ms-booking/contract/`.

## Índice

| Documento | Qué explica |
|---|---|
| [01-arquitectura.md](01-arquitectura.md) | Componentes, dónde corre cada uno y cómo viaja una reserva |
| [02-api-gateway-y-bff.md](02-api-gateway-y-bff.md) | El gateway (única entrada pública), su tabla de rutas y el BFF de la web y la app |
| [03-bus-de-eventos-esb-y-outbox.md](03-bus-de-eventos-esb-y-outbox.md) | Bus de datos, ESB y el **patrón Transactional Outbox** usado en lugar de RabbitMQ |
| [04-contratos.md](04-contratos.md) | Contratos propios y de Booking: REST, gRPC, eventos, versiones y compatibilidad |
| [05-integracion-con-booking.md](05-integracion-con-booking.md) | Flujos con Booking: catálogo, cupos, reserva (saga), cancelación, check-in y stock |
| [06-migracion-movil.md](06-migracion-movil.md) | App móvil .NET MAUI (RDA3): reglas, rutas, decisiones y pruebas |
| [07-seguridad.md](07-seguridad.md) | JWT y roles, X-API-Key de Booking, token entre servicios, secretos y OWASP API Top 10 |
| [08-pruebas.md](08-pruebas.md) | Pruebas unitarias, de integración y E2E (592 casos), Kappa de Cohen y CI |
| [09-observabilidad.md](09-observabilidad.md) | X-Correlation-Id de punta a punta, logs, salud agregada y métricas |
| [10-despliegue.md](10-despliegue.md) | Despliegue en Azure con `desplegar.sh`, encendido y apagado, y costos |
| [11-resiliencia-y-datos.md](11-resiliencia-y-datos.md) | Timeouts, compensaciones, idempotencia, bloqueo de cupos y un esquema por servicio |

## Dónde está el código

Los enlaces abren el archivo en el repositorio.

| Archivo | Qué hay ahí |
|---|---|
| [microservicios/](../microservicios/) | Gateway, BFF y los 12 microservicios |
| [SocioMobileApp/](../SocioMobileApp/) | App móvil .NET MAUI |
| [backend/](../backend/) | API de la tienda (Vercel) |
| [frontend/](../frontend/) | Web React (Vercel) |
| [azure/](../deploy/azure/) | Despliegue en Azure |
| [pruebas/](../pruebas/) | Pruebas con Kappa |

## Contratos incluidos

| Carpeta | Archivo | Dueño | Tipo |
|---|---|---|---|
| `contratos/booking/` | `booking-atracciones-openapi-v3.yaml` | Booking | REST, versión vigente (3.0.0) |
| `contratos/booking/` | `booking-atracciones-openapi-v2.yaml` | Booking | REST, versión anterior (se sigue aceptando) |
| `contratos/booking/` | `inventory.proto` | Booking | gRPC de stock (`InventoryStockService`) |
| `contratos/booking/` | `GUIA_INTEGRACION_SOCIOS.md` | Booking | Guía oficial para las tiendas socias |
| `contratos/descubre-ec/` | `eventos-asyncapi.yaml` | Descubre EC | Eventos de dominio (AsyncAPI) |
| `contratos/descubre-ec/` | `stock-actualizado.schema.json` | Descubre EC | JSON Schema del evento de stock |
| `contratos/descubre-ec/` | `ms-booking-openapi.yaml` | Descubre EC | REST interno del servicio de reservas |
| `contratos/descubre-ec/proto/` | `inventario`, `orden`, `pricing`, `reserva` | Descubre EC | gRPC entre nuestros microservicios |

## Datos rápidos

| Dato | Valor |
|---|---|
| URL base para Booking | `https://descubre-gateway.lemonrock-d96f5081.chilecentral.azurecontainerapps.io/api/v3` |
| Salud del nodo | `GET /api/v3/health` |
| Microservicios | 12 en Azure Container Apps, más el BFF y el gateway (14 apps) |
| Base de datos | Supabase (PostgreSQL), un esquema `ms_*` por servicio |
| Web | Vercel (React) |
| App móvil | .NET MAUI para Android, carpeta `SocioMobileApp/` |

> Las apps de Azure se apagan cuando no hay pruebas para cuidar el crédito. Si `/api/v3/health` responde
> «This Container App is stopped», hay que encenderlas antes de probar.

## Seguridad de esta carpeta

No contiene contraseñas, llaves ni tokens. La `X-API-Key` de Booking, el `JWT_SECRET` y la conexión a la base de datos
están solo como secretos de Azure y en `deploy/azure/.env`, que está excluido de git.
