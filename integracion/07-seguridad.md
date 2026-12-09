# Seguridad

![Seguridad: quién puede llamar a qué](img/07-seguridad.svg)

Cada tipo de cliente entra con su propia credencial y cada ruta exige la que le corresponde. El código está en
`microservicios/*/src/comun/auth.ts` (el mismo archivo en cada servicio).

## Credenciales y guardas

| Quién llama | Credencial | Guarda | Dónde se exige |
|---|---|---|---|
| Turista, operador o administrador (web, app y panel) | `Authorization: Bearer <JWT>` HS256 | `JwtGuard` + `@Roles(...)` | Rutas de turista y de gestión |
| Booking Central | `X-API-Key` (24 caracteres o más) **o** JWT de `ADMIN` | `SocioGuard` | `/api/v3` de reservas, eventos y promociones |
| Otro microservicio | `X-Servicio-Token` (secreto compartido) | `ServicioGuard` | Rutas `/api/v1/internal/…` y gRPC |
| Cualquiera | Ninguna | — | Catálogo, disponibilidad, categorías y salud (solo lectura) |

**Detalles que importan:**

- **El JWT no se acepta con cualquier algoritmo.** Solo HS256: un token con `alg: none` u otro se rechaza. También se
  revisa el vencimiento (`exp`).
- **Las comparaciones de firma y de claves son en tiempo constante** (`timingSafeEqual`), para que el tiempo de respuesta no
  dé pistas sobre la clave.
- **Las claves no se aceptan si son cortas o si falta la variable.** Si `SERVICIOS_TOKEN` tiene menos de 16 caracteres o no
  existe, no entra ninguna llamada interna. La `X-API-Key` exige al menos 24.
- **Las respuestas** son `401` sin credencial válida y `403` con credencial válida pero sin el rol pedido. Todas siguen el
  formato RFC 7807 y nunca incluyen la contraseña ni los identificadores internos de la base.

## Transporte y entrada

- **HTTPS:** Azure Container Apps termina TLS en el ingreso. Solo el gateway tiene ingreso externo; el BFF y los 12
  microservicios tienen ingreso **interno** y no se pueden llamar desde internet.
- **Rutas internas:** `/api/v1/internal/…` no está en la tabla del gateway, así que desde afuera responde 404.
- **CORS:** el gateway usa `enableCors` con la configuración por defecto, que acepta cualquier origen. Es aceptable porque
  las rutas que cambian datos exigen JWT o `X-API-Key` en una cabecera, no una cookie.

## Secretos

| Secreto en Azure | Variable | Para qué |
|---|---|---|
| `database-url` | `DATABASE_URL` | Conexión a Supabase (Session pooler) |
| `jwt-secret` | `JWT_SECRET` (32+ caracteres) | Firmar y verificar los JWT |
| `booking-key` | `BOOKING_API_KEY` (24+ caracteres) | Clave compartida con Booking |
| `servicios-token` | `SERVICIOS_TOKEN` | Llamadas entre microservicios (lo genera `desplegar.sh`) |

Los valores salen de `deploy/azure/.env`, que está en `.gitignore`. Las apps los reciben como `secretref:` y el script
nunca los imprime. En CI, `gitleaks` revisa todo el historial de git en busca de claves.

## OWASP API Security Top 10

| Riesgo | Situación en Descubre EC | Estado |
|---|---|---|
| API1 Acceso a objetos ajenos | El servidor decide el dueño, no el navegador | Cubierto |
| API2 Autenticación rota | JWT con algoritmo fijo, API Key, comparación en tiempo constante | Cubierto |
| API3 Propiedades expuestas | Solo se devuelven los campos del contrato | Cubierto |
| API4 Consumo sin límite | Límite de peticiones (Throttler) en la API de la tienda; el gateway no tiene | **Pendiente** |
| API5 Funciones sin permiso | `@Roles` en las rutas de gestión | Cubierto |
| API6 Flujos de negocio | Regla de 24 h para cancelar; cupos con `FOR UPDATE` | Cubierto |
| API7 SSRF | No se llaman URLs que mande el usuario | No aplica |
| API8 Mala configuración | Helmet en la API de la tienda, CORS, rutas `/internal` sin publicar | Cubierto |
| API9 Inventario de APIs | Contratos versionados y catálogo de rutas | Cubierto |
| API10 Consumo inseguro | Las respuestas de Booking se validan antes de usarlas | Cubierto |

**Lo que queda pendiente:**

- El gateway no limita cuántas peticiones puede hacer un cliente por minuto (API4).
- Los microservicios no usan Helmet. Como no son públicos, el riesgo es bajo, pero el gateway debería agregar esas
  cabeceras.

## Dónde está el código

Los enlaces abren el archivo en el repositorio.

| Archivo | Qué hay ahí |
|---|---|
| [auth.ts](../microservicios/ms-booking/src/comun/auth.ts) | `JwtGuard`, `@Roles`, `SocioGuard` y `ServicioGuard` (igual en cada servicio) |
| [grpc.ts](../microservicios/ms-booking/src/comun/grpc.ts) | Token entre servicios en las llamadas gRPC |
| [app.ts](../microservicios/gateway/src/app.ts) | CORS del gateway |
| [rutas.ts](../microservicios/gateway/src/rutas.ts) | Lo que no está en la tabla responde 404 |
| [desplegar.sh](../deploy/azure/desplegar.sh) | Secretos de Azure (`secretref`) y largo mínimo de las claves |
| [.env.example](../deploy/azure/.env.example) | Plantilla de variables (sin valores reales) |
| [ci.yml](../.github/workflows/ci.yml) | gitleaks, CodeQL y `npm audit` |
