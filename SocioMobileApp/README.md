# Descubre EC — App móvil (.NET MAUI) · RDA3

App Android para el **turista final** de Descubre EC. Es **solo un cliente HTTP** de la API ya desplegada en Azure:
no modifica el backend, no cambia el contrato OpenAPI v3 con Booking Central y no inventa rutas.

| | |
|---|---|
| Framework | .NET MAUI 10 (C# / XAML), MVVM con CommunityToolkit.Mvvm |
| Plataforma | Android (`net10.0-android`, mínimo Android 7.0) |
| Paquetes | CommunityToolkit.Mvvm 8.4.0 · QRCoder 1.6.0 |
| Configuración | `Config/ApiConfig.cs` (único lugar con las URLs) |

## Rutas reales usadas (§2.1 de la guía)

La app usa las mismas rutas que la web de Descubre EC (el BFF detrás del API Gateway), como turista con sesión. No usa
las rutas `/api/v3` de Booking: exigen la `X-API-Key` del socio y esa llave no puede viajar dentro de un APK.

| Función | Método + ruta | Body / query | Respuesta |
|---|---|---|---|
| Iniciar sesión | `POST {AuthUrl}auth/login` | `{ email, password }` | `{ access_token, token_type: "Bearer", expires_at, user }` |
| Crear cuenta | `POST {AuthUrl}auth/register` | `{ nombre, apellido, documento, email, telefono, password }` | igual que el login |
| Vincular con Booking | `PUT {BffUrl}turistas/mi-cuenta` + `Authorization: Bearer` | `{ nombres, apellidos, documento, telefono }` | turista en ms-identity |
| Listar catálogo | `GET {BffUrl}atracciones?limit=100` | — | `{ data: [...], metadata }` |
| Detalle | `GET {BffUrl}atracciones/{id}` | — | objeto atracción |
| Disponibilidad (turnos y cupos) | `GET {BffUrl}atracciones/{id}/availability?date=AAAA-MM-DD` | `date` | `{ date, available_spots, slots: [{ time, capacity, available }], unavailable_reason? }` |
| Crear reserva | `POST {BffUrl}atracciones/{id}/reservations` + `Idempotency-Key` + `Authorization: Bearer` | `{ date, time, ticket_count, children?, seniors?, students?, customer_name, customer_email, customer_phone, customer_document, payment_method }` | reserva `{ reservation_id, code, status, date, time, ticket_count, total_price, attraction, ... }` |
| Mis reservas | `GET {BffUrl}atracciones/reservations` + `Authorization: Bearer` | — | `[ reserva, ... ]` |
| Cancelar | `POST {BffUrl}atracciones/reservations/{id}/cancel` + `Idempotency-Key` + `Authorization: Bearer` | `{ reason }` | reserva con `status: "CANCELLED"` |

`AuthUrl` = API de la tienda en Vercel · `BffUrl` = `https://<gateway>/bff/v1/` (ver `Config/ApiConfig.cs`).

## Pantallas (navegación con Shell, sin TabBar)

Inicio (logo) → **Iniciar sesión** o **Crear cuenta** → Catálogo (buscador: destino, fecha y personas) →
Detalle (fecha, turnos con aforo, entradas por edad, titular, **Reservar**) → Voucher QR.
«Mis Reservas» desde la barra superior. Sin sesión, la app siempre entra por el inicio de sesión.

## Roles

La app es **solo para el turista** (guía RDA3 §1.1 y §10): no hay consola de administración. Un ADMIN u
OPERADOR puede iniciar sesión y reservar como cliente; la app le indica que la gestión está en el panel web.

## Reglas cumplidas

| Regla de la guía | Implementación |
|---|---|
| Sin carrito | Una reserva atómica por `POST`, con `Idempotency-Key` (`Guid`) generada una vez por intento y timeout de 45 s |
| Sin mocks | Lista vacía → «No hay servicios disponibles» + Reintentar; error → mensaje + Reintentar; sin precio → «Precio no disponible» |
| Sin administración | Solo flujos del turista |
| Modelo tolerante | `[JsonExtensionData]` + `JsonCampos`: ids, precios `{currency,total}`, fotos `[{url}]` y listas `{data:[...]}` |
| HTTP | `HttpClient` único; cabeceras por `HttpRequestMessage`; errores RFC 7807 (`detail`/`message`) |
| En vivo | Pull-to-refresh y sondeo de 12 s (catálogo y Mis Reservas) y de 10 s (turnos), detenido en `OnDisappearing` |
| Cancelación 24 h | Botón solo si faltan ≥ 24 h; el backend decide; refresco inmediato y descarte de sondeos viejos (`_epoca`) |
| Voucher | QR con el código real `BOOKING-RESERVA:DEC-XXXXXX` (QRCoder) |
| Secretos | Ninguno en el APK; sesión en `SecureStorage` |

## Compilar (PowerShell, un comando por línea)

```powershell
cd SocioMobileApp
dotnet restore
dotnet build -f net10.0-android
dotnet publish -f net10.0-android -c Release -p:AndroidPackageFormat=apk
```

El APK firmado queda en `bin\Release\net10.0-android\publish\ec.descubre.sociomobileapp-Signed.apk`.
Si el SDK de Android no está en la ruta por defecto, agrega `-p:AndroidSdkDirectory=<ruta> -p:JavaSdkDirectory=<JDK 17>`.
