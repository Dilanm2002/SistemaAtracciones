# 6. Migración a móvil (RDA3) — App .NET MAUI

Resumen de lo esencial de la app móvil. El código y su README están en `SocioMobileApp/`.

## Qué se pidió

Booking Central pidió a cada tienda socia una app móvil que consuma **su propia API ya desplegada**. A Descubre EC le
correspondió **.NET MAUI**. Reglas de la guía de migración:

| Regla | Cómo se cumplió |
|---|---|
| No modificar el backend ni los contratos v3 | Todo el código está en `SocioMobileApp/`; cero cambios al backend |
| Sin carrito | Cada reserva es un solo `POST` atómico |
| Sin datos inventados | Errores con *Reintentar*; «Precio no disponible» si falta un precio |
| Sin consola de administración | Solo turista; el administrador y el operador reservan como clientes |
| Navegación con Shell | Rutas `inicio`, `acceso`, `catalogo` y las registradas `detalle`, `registro`, `misreservas`, `voucher` |
| Idempotencia, sondeo, 24 h y QR | `Idempotency-Key`, sondeos de 10–12 s, regla de 24 h y voucher con QR |

## Cómo se conecta al sistema

![Pantallas de la app y conexión con el sistema](img/06-movil.svg)

**Decisión clave:** la app usa el BFF con el **token del turista** y no `/api/v3`, porque esas rutas exigen la
`X-API-Key` de Booking y un APK se puede descompilar: la llave quedaría expuesta. Las reservas hechas en el teléfono
descuentan los mismos cupos que consulta Booking, así que Booking las ve al instante.

| Función | Ruta |
|---|---|
| Iniciar sesión / crear cuenta | `POST /api/v1/auth/login` y `/auth/register` |
| Vincular el turista con ms-identity | `PUT /bff/v1/turistas/mi-cuenta` |
| Catálogo | `GET /bff/v1/atracciones?limit=100` |
| Ficha | `GET /bff/v1/atracciones/{id}` |
| Turnos y cupos | `GET /bff/v1/atracciones/{id}/availability?date=` |
| Reservar | `POST /bff/v1/atracciones/{id}/reservations` + `Idempotency-Key` |
| Mis reservas | `GET /bff/v1/atracciones/reservations` |
| Cancelar | `POST /bff/v1/atracciones/reservations/{id}/cancel` + `Idempotency-Key` |

## Arquitectura de la app

| Capa | Contenido |
|---|---|
| `Config/ApiConfig.cs` | Único lugar con las URL, tiempos máximos (20 s lectura, 45 s reserva), sondeos y regla de 24 h |
| `Services/` | `ApiService` (un solo `HttpClient`, `X-Correlation-Id` por petición, errores RFC 7807) y `SesionService` (token cifrado en `SecureStorage`) |
| `Models/` | Modelos tolerantes (`JsonCampos`), validación de cédula y tarjeta (Luhn), formas de pago |
| `ViewModels/` | MVVM con CommunityToolkit.Mvvm 8.4.0 |
| `Views/` | 7 pantallas y un diálogo propio con el estilo de la web |

## Funciones

1. Inicio por el login (con el logo del sistema) y registro con las mismas validaciones de la web.
2. Buscador igual al de la web: destino, fecha y personas; búsqueda sin tildes.
3. Detalle con turnos en vivo, entradas por edad (incluidos infantes) y datos del titular precargados.
4. Checkout completo: tarjeta (Luhn, marca, vencimiento, CVV; solo se envían marca, 4 últimos dígitos, titular y
   vencimiento), transferencia y pago en el punto de encuentro; notas y aceptación de la política.
5. Mis Reservas al instante (precarga), cancelación con la regla de 24 h y voucher con QR `BOOKING-RESERVA:<código>`.
6. Fotos livianas: variante WebP `?w=480` (13 KB en lugar de 216 KB).

## Pruebas (emulador Pixel 8, APK firmado de Release)

| Caso | Resultado |
|---|---|
| Registro y sincronización con ms-identity | Cuenta vinculada |
| Catálogo y búsqueda «APK» | 33 experiencias; aparece «APK Descubre EC» |
| Transferencia | Reserva pendiente |
| Tarjeta inválida / válida | Rechazada en el teléfono / reserva con pago `PAID` |
| Infante | `infant_count: 1`; los cupos bajan de 16 a 13 |
| Cancelación con 24 h o más | `REFUNDED` y los cupos vuelven |
| Turnos de «APK Descubre EC» | 09:00 · 30 cupos y 14:00 · 30 cupos |

## Cómo compilar

```powershell
cd SocioMobileApp
dotnet restore
dotnet build -f net10.0-android
dotnet publish -f net10.0-android -c Release -p:AndroidPackageFormat=apk
```

APK: `SocioMobileApp\bin\Release\net10.0-android\publish\ec.descubre.sociomobileapp-Signed.apk`. Requisitos: .NET 10,
carga `maui-android`, JDK 17 y SDK de Android.

## Pendientes

1. Probar el APK en un celular real.
2. Versión para iOS (requiere Mac y cuenta de Apple).
3. Firma con llave propia para publicar en una tienda.

## Dónde está el código

Los enlaces abren el archivo en el repositorio.

| Archivo | Qué hay ahí |
|---|---|
| [ApiConfig.cs](../SocioMobileApp/Config/ApiConfig.cs) | URL del gateway y tiempos de espera |
| [ApiService.cs](../SocioMobileApp/Services/ApiService.cs) | Todas las llamadas HTTP, errores RFC 7807 y `X-Correlation-Id` |
| [SesionService.cs](../SocioMobileApp/Services/SesionService.cs) | Sesión guardada en SecureStorage |
| [LoginViewModel.cs](../SocioMobileApp/ViewModels/LoginViewModel.cs) | Inicio de sesión |
| [RegistroViewModel.cs](../SocioMobileApp/ViewModels/RegistroViewModel.cs) | Registro y validación de cédula |
| [CatalogoViewModel.cs](../SocioMobileApp/ViewModels/CatalogoViewModel.cs) | Catálogo |
| [DetalleViewModel.cs](../SocioMobileApp/ViewModels/DetalleViewModel.cs) | Detalle, turnos, pago e `Idempotency-Key` |
| [MisReservasViewModel.cs](../SocioMobileApp/ViewModels/MisReservasViewModel.cs) | Mis reservas y cancelación |
| [VoucherViewModel.cs](../SocioMobileApp/ViewModels/VoucherViewModel.cs) | Voucher con QR |
| [Validaciones.cs](../SocioMobileApp/Models/Validaciones.cs) | Validaciones (nombre, teléfono, contraseña, cédula) |
| [Pago.cs](../SocioMobileApp/Models/Pago.cs) | Tarjeta: Luhn y detección de marca |
| [SocioMobileApp/Views/](../SocioMobileApp/Views/) | Pantallas XAML |
| [SocioMobileApp/README.md](../SocioMobileApp/README.md) | Cómo compilar y probar |
