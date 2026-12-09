# Registro RDA3 — App móvil .NET MAUI · Descubre EC · v1.0

> **Antes de copiar:** continúa el cuaderno del Reto 2 (hojas 1–50). Cada hoja del cuaderno universitario tiene dos
> carillas: la **cara A** va al frente y la **cara B** al reverso; cada una es una página completa. Cada tema sigue el mismo orden de las auditorías:
> **concepto → situación encontrada → hallazgo → corrección o implementación → evidencia → lección → estado**.

---

# RDA3 — Aplicación móvil del turista

## Hoja 51 · cara A — Portada e índice de la parte móvil

**Proyecto:** Descubre EC, sistema de reservas de atracciones turísticas del Ecuador.
**Entrega:** RDA3, aplicación móvil para socios de Booking Central. **Framework asignado:** .NET MAUI.
**Estudiante:** Dilan Nicolás Mena Vera. **Fechas de trabajo:** 27 de noviembre a 8 de diciembre de 2026.

**Qué pidió el docente.** Cada grupo socio de Booking Central debía construir una aplicación móvil que consuma su propia
API ya desplegada, sin cambiar el backend ni el contrato con Booking. A cada integrante se le asignó un framework
distinto; a este proyecto le correspondió **Microsoft .NET MAUI**, con C# y XAML.

**Qué se entregó.** Una aplicación Android llamada *Descubre EC* para el turista final. Permite iniciar sesión o crear
una cuenta, buscar atracciones como en la web, ver los turnos con cupos en vivo, reservar con todas las formas de pago de
la web, ver *Mis Reservas*, cancelar respetando la regla de 24 horas y mostrar un voucher con código QR.

| Hoja | Tema |
|---|---|
| 52 | Requisitos de la guía y decisiones iniciales |
| 53 | Arquitectura interna de la app (MVVM y Shell) |
| 54 | Integración con el backend: BFF y no `/api/v3` |
| 55 | Inicio de sesión, registro y roles |
| 56 | Modelos tolerantes, errores y cero datos inventados |
| 57 | Catálogo y buscador igual al de la web |
| 58 | Detalle, turnos en vivo y reserva idempotente |
| 59 | Formas de pago y checkout completo |
| 60 | Mis Reservas, cancelación y voucher QR |
| 61 | Diseño visual: logo, iconos y diálogos propios |
| 62 | Rendimiento: imágenes y consultas |
| 63 | Migración de Azure y control de costos |
| 64 | Pruebas en el emulador y con Booking |
| 65 | Pendientes, lecciones y firma |

**Códigos de hallazgo.** En esta parte cada hallazgo usa el prefijo **M3-** (móvil, RDA3) seguido de un número, igual que
los códigos S7 a S11 de las hojas anteriores. Cada uno indica su estado al final: *corregido*, *implementado* o
*pendiente*.

**Resumen en números.**

| Indicador | Valor |
|---|---|
| Archivos de código C# y XAML | 40 |
| Líneas de código de la app | 3 380 |
| Pantallas | 7 (inicio, login, registro, catálogo, detalle, Mis Reservas, voucher) |
| Rutas del backend usadas | 9, todas existentes |
| Cambios al backend | 0 |
| Hallazgos registrados | 20 (M3-01 a M3-20) |
| Commits de la app | 5 (28-nov-2026) |

---

## Hoja 51 · cara B — Portada e índice de la parte móvil (continuación)

**Dónde encaja la app en el sistema.** Descubre EC ya tenía tres clientes: la web del turista, el panel de administración
y Booking Central. La app móvil es el cuarto cliente y usa exactamente el mismo backend:

| Componente | Dónde corre | Papel para la app |
|---|---|---|
| App móvil .NET MAUI | Teléfono Android | Pantallas del turista |
| API de la tienda (NestJS) | Vercel | Inicio de sesión, registro y fotos (`/media/`) |
| API Gateway | Azure Container Apps (único con acceso público) | Recibe `/bff/v1` y `/api/v3` y los reparte |
| BFF web (`bff-web`) | Azure, interno | Une los datos de los microservicios para la web y la app |
| 12 microservicios | Azure, internos | Catálogo, precios, inventario, reservas, pagos, reembolsos, identidad… |
| Base de datos | Supabase (PostgreSQL) | Un esquema `ms_*` por servicio |

**Camino de una reserva hecha en el teléfono.** App → Gateway → BFF → ms-booking → ms-inventory (descuenta cupos) y
ms-payment (registra el pago). La respuesta vuelve por el mismo camino. Booking Central consulta esos mismos cupos por
`/api/v3`, por eso ve la reserva al instante.

**Glosario de esta parte.**

| Término | Significado |
|---|---|
| .NET MAUI | Framework de Microsoft para hacer apps nativas con C# y XAML |
| MVVM | Patrón que separa modelo, vista y lógica de la vista |
| Shell | Sistema de navegación de MAUI por rutas, como las URL de una web |
| BFF | Backend hecho a la medida de un tipo de cliente |
| Idempotency-Key | Identificador que evita duplicar una operación si se repite |
| SecureStorage | Almacén cifrado del teléfono para datos sensibles |
| RFC 7807 | Formato estándar para los errores de una API |

**Cronología.**

| Fecha | Trabajo |
|---|---|
| 27–28 nov | Lectura de la guía, estructura de la app, pantallas y pruebas en el emulador |
| 28 nov | Suscripción de Azure deshabilitada; redespliegue en una cuenta nueva |
| 30 nov | Entrega; Booking prueba la URL nueva; se crea «APK Descubre EC» |
| 3 dic | Se crea «Mobil Descubre EC» para las pruebas de Booking |
| 8 dic | Revisión de costos y este registro |

---

## Hoja 52 · cara A — Requisitos de la guía y decisiones iniciales

**Concepto.** Una aplicación móvil de integración no es un sistema nuevo: es **un cliente más** de las mismas APIs. Si la
app necesita algo que la API no ofrece, la solución correcta es adaptarse al contrato, no cambiarlo, porque otros
sistemas (Booking Central y la web) dependen de él.

**Reglas de la guía de Paúl (Booking Central).** La guía de migración RDA3 fijó estas reglas para todos los socios:

1. **No modificar el backend ni los contratos v3** que ya usa Booking.
2. **Sin carrito de compras:** cada reserva es una operación atómica e individual.
3. **Sin datos inventados (mocks):** si la API no responde, la app lo dice; nunca muestra precios o cupos falsos.
4. **Sin consola de administración:** la app es solo para el turista.
5. **Navegación con Shell** de MAUI, sin barra de pestañas.
6. **Idempotency-Key** en cada operación que cambia datos, **sondeo** para ver cupos en vivo, la **regla de 24 horas**
   para cancelar y un **voucher con QR**.

**Situación encontrada.** El proyecto ya tenía una web responsiva (React) con una auditoría móvil cerrada en octubre
(MOV-001 a MOV-020), pero no existía ninguna aplicación nativa. La entrega era el lunes 30 de noviembre y esa misma
semana era la única para hacer pruebas con Booking.

**Decisiones tomadas.**

| Decisión | Motivo |
|---|---|
| .NET MAUI 10, solo Android (`net10.0-android`) | Framework asignado; Android permite probar con un APK sin cuenta de tienda |
| MVVM con CommunityToolkit.Mvvm 8.4.0 | Separa la lógica de la pantalla y genera las propiedades observables |
| QRCoder 1.6.0 | Genera el QR del voucher dentro del teléfono, sin servicios externos |
| Carpeta propia `SocioMobileApp/` | Ningún archivo del backend ni de la web se toca |
| Todas las URL en `Config/ApiConfig.cs` | Un solo lugar para cambiar el servidor |

**Hallazgo M3-01 — ¿Incluir la administración en el móvil?** Al revisar los roles se vio que la web tiene un panel para
administrador y operador, y se consideró llevarlo al teléfono. **Decisión:** se siguió la guía al pie de la letra («deja
como dice Paúl»). El administrador y el operador pueden iniciar sesión, pero en la app solo reservan como clientes, y la
app les indica que la gestión está en el panel web.

**Lección.** Antes de escribir código hay que leer la guía completa y anotar cada regla como un requisito verificable. Así
cada pantalla se pudo revisar contra una lista concreta y no contra una idea general.

**Estado:** implementado. Las seis reglas se cumplen y se verifican en las hojas siguientes.

---

## Hoja 52 · cara B — Requisitos de la guía y decisiones iniciales (continuación)

**Cómo se verificó cada regla de la guía.**

| Regla | Dónde se cumple | Cómo se comprobó |
|---|---|---|
| No tocar el backend | Todo el código está en `SocioMobileApp/` | `git log` de la app: ningún commit toca `microservicios/` |
| Sin carrito | `DetalleViewModel.ReservarAsync` hace un solo `POST` | Cada reserva de prueba generó un código propio |
| Sin mocks | No existe ningún dato escrito a mano en la app | Con Azure apagado la app muestra el error y *Reintentar* |
| Sin administración | No hay pantallas de gestión | Un administrador solo ve el aviso y reserva como cliente |
| Shell sin pestañas | `AppShell.xaml` con rutas | Navegación probada en el emulador |
| Idempotencia, sondeo, 24 h y QR | Hojas 58 y 60 | Casos 5 a 9 de la hoja 64 |

**Qué es .NET MAUI por dentro.** Es la evolución de Xamarin.Forms. Un solo proyecto en C# genera la app para Android,
iOS, Windows y macOS. Cada control de XAML (`Button`, `Entry`, `CollectionView`) se traduce mediante un *handler* en el
control nativo de cada plataforma; en Android, un `Entry` se convierte en un `EditText`. Por eso la app se ve y se
comporta como una app nativa y no como una página web dentro de un marco.

**Requisitos para compilar.**

1. SDK de .NET 10 y la carga de trabajo `maui-android` (`dotnet workload install maui-android`).
2. JDK 17 de Microsoft, que usa la cadena de compilación de Android.
3. SDK de Android con la plataforma de destino y un emulador (se usó el perfil **Pixel 8**).

**Comandos de compilación (uno por línea).**

1. `dotnet restore` descarga los paquetes NuGet.
2. `dotnet build -f net10.0-android` compila en modo de depuración.
3. `dotnet publish -f net10.0-android -c Release -p:AndroidPackageFormat=apk` genera el APK firmado.

**Hallazgo — el SDK no estaba en la ruta por defecto.** La primera compilación no encontró el SDK de Android ni el JDK.
**Corrección:** se pasan las rutas con `-p:AndroidSdkDirectory=…` y `-p:JavaSdkDirectory=…`, y se dejó escrito en el
README para que cualquier compañero pueda compilar.

**Por qué solo Android.** iOS necesita una Mac para compilar y una cuenta de desarrollador de Apple. La guía pedía un APK
para probar; por eso el proyecto apunta solo a `net10.0-android` y la versión de iOS queda como pendiente (hoja 65).

**Reflexión.** Una lista de reglas convertida en tabla de verificación sirve también como guion para la defensa: cada fila
se puede demostrar en el teléfono.

---

## Hoja 53 · cara A — Arquitectura interna de la app (MVVM y Shell)

**Concepto.** MVVM (*Model–View–ViewModel*) separa tres responsabilidades: el **modelo** representa los datos que llegan de
la API, la **vista** (XAML) solo dibuja, y el **ViewModel** contiene el estado y los comandos. La vista se conecta al
ViewModel con *data binding*, así que la lógica se puede cambiar sin tocar el diseño.

**Estructura de carpetas implementada.**

| Carpeta | Contenido |
|---|---|
| `Config/` | `ApiConfig`: URL del BFF, URL de autenticación, tiempos máximos, sondeos y regla de 24 h |
| `Models/` | `ServicioModel`, `TurnoModel`, `TicketCategoria`, `ReservaModel`, `SesionUsuario`, `Pago`, `Validaciones`, `JsonCampos` |
| `Services/` | `ApiService` (todas las llamadas HTTP) y `SesionService` (sesión cifrada) |
| `ViewModels/` | Catálogo, Detalle, Login, Registro, Mis Reservas y Voucher |
| `Views/` | Las 7 pantallas más `DialogoPage`, la hoja inferior propia para avisos |
| `Resources/` | Más de 80 iconos SVG, el logo, fuentes Poppins, colores y estilos de la web |

**Navegación con Shell.** `AppShell` define tres rutas principales (`inicio`, `acceso`, `catalogo`) y registra las rutas
secundarias `detalle`, `voucher`, `misreservas` y `registro`. Los datos viajan entre pantallas como parámetros de
navegación; por ejemplo, el catálogo abre el detalle con la atracción, la fecha y el número de personas ya elegidos.

**Inyección de dependencias.** En `MauiProgram.cs` se registran los servicios y las pantallas. `ApiService` y
`SesionService` son únicos para toda la app (*singleton*), igual que el catálogo y Mis Reservas, para que sus listas se
conserven al ir y volver. El detalle, el login, el registro y el voucher se crean nuevos en cada visita.

**Hallazgo M3-02 — Un solo `HttpClient`.** En la primera versión cada servicio podía crear su propio cliente HTTP. En
Android eso agota las conexiones y repite el saludo TLS en cada llamada. **Corrección:** un único `HttpClient` para toda
la app, con las cabeceras puestas en cada `HttpRequestMessage` (token, `Idempotency-Key`) y no en el cliente compartido,
para que una petición no herede la cabecera de otra.

**Flujo de una pantalla.** Al aparecer, la vista llama a `IniciarAsync` del ViewModel; este pide los datos a `ApiService`,
los convierte en modelos y los pone en una `ObservableCollection`. La vista se redibuja sola. Al desaparecer, la vista
llama a `Detener` para cortar el sondeo.

**Lección.** Separar desde el inicio las llamadas HTTP en un solo servicio permitió cambiar la URL del servidor en un
minuto cuando Azure se migró de cuenta (hoja 63).

**Estado:** implementado.

---

## Hoja 53 · cara B — Arquitectura interna de la app (MVVM y Shell) (continuación)

**Inyección de dependencias en `MauiProgram.cs`.**

| Clase | Vida | Motivo |
|---|---|---|
| `SesionService` | Única | Una sola sesión para toda la app |
| `ApiService` | Única | Un solo `HttpClient` (hallazgo M3-02) |
| `CatalogoViewModel` y `CatalogoPage` | Única | Conserva la lista al volver del detalle |
| `MisReservasViewModel` y `MisReservasPage` | Única | La lista aparece al instante (hoja 60) |
| `DetalleViewModel`, `LoginViewModel`, `RegistroViewModel`, `VoucherViewModel` | Nueva cada vez | Cada visita empieza limpia |

**Atributos de CommunityToolkit.Mvvm.** En lugar de escribir a mano cada propiedad con su aviso de cambio, se usan
atributos y el compilador genera el código:

1. `[ObservableProperty]` sobre un campo `cargando` genera la propiedad `Cargando`, que avisa a la pantalla al cambiar.
2. `[RelayCommand]` sobre un método `BuscarAsync` genera `BuscarCommand`, que el botón usa en XAML.
3. `[RelayCommand(AllowConcurrentExecutions = false)]` desactiva el botón mientras el comando está en curso; así se evita
   el doble toque al pagar o al cancelar.

**Ciclo de vida de una pantalla.**

| Evento | Qué hace la app |
|---|---|
| `OnAppearing` | Llama a `IniciarAsync`: lee la sesión, arranca el sondeo y carga los datos |
| `OnDisappearing` | Llama a `Detener`: corta el sondeo para no gastar datos ni batería |

**Configuración global.** Al arrancar, `MauiProgram` fija la cultura **es-EC** (fechas y dinero de Ecuador aunque el
teléfono esté en otro idioma) y registra las fuentes Open Sans y Poppins, las mismas de la web.

**Rutas de Shell.**

| Ruta | Tipo | Pantalla |
|---|---|---|
| `//inicio` | Principal | Logo y decisión inicial |
| `//acceso` | Principal | Iniciar sesión |
| `//catalogo` | Principal | Buscador y lista |
| `registro`, `detalle`, `misreservas`, `voucher` | Registradas | Se apilan sobre la principal |

Las rutas con `//` reemplazan toda la pila; las registradas se apilan y el botón de atrás regresa a la anterior.

**Lección.** Decidir si una clase es única o nueva define si una lista aparece al instante o empieza vacía.

---

## Hoja 54 · cara A — Integración con el backend: BFF y no `/api/v3`

**Concepto.** Un **BFF** (*Backend for Frontend*) es una capa del servidor hecha para un tipo de cliente. En Descubre EC el
BFF (`bff-web`) une los datos de 12 microservicios en las respuestas que necesitan la web y ahora el móvil. Está detrás
del **API Gateway** en Azure, que publica `/bff/v1` para nuestros clientes y `/api/v3` para Booking.

**Situación encontrada.** La guía permitía usar cualquier ruta real del socio. La primera idea fue consumir `/api/v3`, que es
la API que ya usa Booking y está documentada en el contrato.

**Hallazgo M3-03 — La llave de Booking no puede viajar en un APK.** Las rutas `/api/v3` exigen la cabecera `X-API-Key` del
socio. Un APK se puede descomprimir y leer, así que cualquier persona que instale la app obtendría la llave y podría
reservar a nombre de Booking. **Corrección:** la app usa las rutas del BFF con el **token del turista**, igual que la web.
Así cada reserva queda asociada a una persona real y no se reparte ningún secreto.

**Rutas usadas (todas existían antes de la app).**

| Función | Ruta |
|---|---|
| Iniciar sesión y crear cuenta | `POST /api/v1/auth/login` y `/auth/register` (tienda en Vercel) |
| Vincular el turista con Booking | `PUT /bff/v1/turistas/mi-cuenta` |
| Catálogo | `GET /bff/v1/atracciones?limit=100` |
| Ficha | `GET /bff/v1/atracciones/{id}` |
| Turnos y cupos | `GET /bff/v1/atracciones/{id}/availability?date=` |
| Reservar | `POST /bff/v1/atracciones/{id}/reservations` |
| Mis reservas | `GET /bff/v1/atracciones/reservations` |
| Cancelar | `POST /bff/v1/atracciones/reservations/{id}/cancel` |

**Hallazgo M3-04 — El catálogo llegaba cortado.** El BFF devuelve 20 atracciones por página. Con 33 atracciones la app
mostraba solo 20 y parecía que faltaban datos. **Corrección:** la app pide `?limit=100`, una opción que el BFF ya tenía,
sin cambiar el servidor. La evidencia se vio el 30 de noviembre: la app mostró «33 experiencias disponibles».

**Por qué la reserva del móvil llega a Booking.** El BFF reenvía la reserva a ms-booking, que descuenta los cupos en
ms-inventory. Esos son los mismos cupos que consulta Booking por `/api/v3/atracciones/{id}/disponibilidad`, así que una
reserva hecha en el teléfono se refleja de inmediato en Booking y en la web.

**Lección.** Antes de elegir una ruta hay que preguntarse quién la va a llamar y qué secreto necesita. La ruta correcta
para un cliente público es la que usa la identidad del usuario, nunca la llave de otro sistema.

**Estado:** corregido.

---

## Hoja 54 · cara B — Integración con el backend: BFF y no `/api/v3` (continuación)

**Anatomía de una petición (`ApiService.EnviarAsync`).** Todas las llamadas de la app pasan por un solo método:

1. Crea un `HttpRequestMessage` nuevo con la cabecera `Accept: application/json`.
2. Agrega **`X-Correlation-Id`** con un `Guid` nuevo; el gateway y los microservicios lo escriben en sus registros, así se
   puede seguir una petición del teléfono por todos los servicios (tema 10.5 del Reto 2).
3. Si la operación cambia datos, agrega la `Idempotency-Key`.
4. Si la ruta es del turista, agrega `Authorization: Bearer <token>`; si no hay sesión, falla antes de salir.
5. Serializa el cuerpo en JSON (UTF-8).
6. Aplica un tiempo máximo propio con `CancellationTokenSource` (20 s en lecturas, 45 s en reservas). El `HttpClient`
   compartido tiene tiempo infinito para que cada petición decida el suyo.
7. Lee la respuesta; si es un error, la convierte en `ApiException` con el código y el mensaje del servidor.

**Errores de red traducidos al usuario.**

| Situación técnica | Mensaje en la app |
|---|---|
| Se agotó el tiempo | «El servidor tardó demasiado en responder.» |
| Sin conexión o DNS | «No se pudo conectar con el servidor. Revisa tu conexión.» |
| 401 en una ruta con sesión | Se cierra la sesión y se pide entrar de nuevo |
| Cualquier otro error | El `detail`, `message` o `title` que envía el servidor |

**Cómo enruta el gateway.** El gateway revisa el inicio de la ruta: `/bff/v1/...` va al BFF, que la convierte en
`/api/v1/...`; `/api/v3/atracciones` va al catálogo; `/api/v3/atracciones/{id}/disponibilidad` va a ms-inventory; las
reservas de Booking van a ms-booking. La app nunca habla con un microservicio directamente: todos son internos y solo el
gateway tiene acceso público.

**Por qué el login va a Vercel y no al gateway.** El inicio de sesión y el registro son de la API de la tienda, la misma
que usa la web. Esa API firma el token y el BFF lo acepta. Si la app pidiera el token por otro camino, el turista tendría
dos cuentas distintas.

**Cupos sin sobreventa.** Cuando llega una reserva, ms-inventory **bloquea la fila del turno** dentro de una transacción
antes de descontar. Si dos personas reservan el mismo turno al mismo tiempo (una en el teléfono y otra en Booking), se
atienden una detrás de otra y nunca se vende más del cupo. Si no alcanza, responde 409 con un mensaje como «Solo quedan 3
cupo(s) para las 09:00».

**Lección.** Centralizar todas las llamadas en un método permitió aplicar las cabeceras, los tiempos y los errores de la
misma forma en las nueve rutas.

---

## Hoja 55 · cara A — Inicio de sesión, registro y roles

**Concepto.** La **autenticación** confirma quién es el usuario; la **autorización** decide qué puede hacer. El servidor
entrega un token *Bearer* y el cliente lo envía en la cabecera `Authorization` de cada petición protegida.

**Situación encontrada.** El flujo de la web permite ver el catálogo sin iniciar sesión. En la primera versión de la app
pasaba lo mismo: abría directamente en el catálogo.

**Hallazgo M3-05 — La app debía entrar primero por el login.** Se pidió que el usuario vea primero el inicio de sesión y,
solo después de entrar, use las funciones de su rol. **Corrección:** se creó `InicioPage`, que muestra el logo del sistema y
decide a dónde ir: si hay una sesión guardada va al catálogo; si no, va a la pantalla de acceso.

**Hallazgo M3-06 — Pantalla negra al arrancar con sesión.** La navegación se hacía en `OnAppearing`, antes de que Shell
terminara de armarse, y el teléfono quedaba en negro. **Corrección:** se retrasó la decisión con
`Dispatcher.DispatchDelayed` de 600 ms; la app muestra el logo un instante y luego navega sin fallar.

**Registro.** La pantalla de crear cuenta pide nombres, apellidos, cédula, correo, teléfono y contraseña, con las mismas
validaciones de la web: cédula ecuatoriana con dígito verificador, teléfono ecuatoriano y contraseña de al menos 8
caracteres con letras y números. Después de registrarse, la app llama a `PUT /turistas/mi-cuenta` para que el turista
exista también en ms-identity, el servicio que comparte con Booking.

**Hallazgo M3-07 — Dos bases de datos de usuarios.** Al probar, una cédula que ya existía en la web se pudo registrar otra
vez. La explicación: el login de la tienda (Vercel) y ms-identity (Azure) son bases distintas. **Corrección:** la app
sincroniza la cuenta con ms-identity en cada inicio de sesión del turista. La cuenta de prueba quedó vinculada con el
código `DEC-USR-25`.

**Roles.**

| Rol | Qué hace en la app |
|---|---|
| Turista | Todo el flujo: buscar, reservar, ver y cancelar sus reservas |
| Administrador u operador | Inicia sesión y reserva como cliente; la app le recuerda que la gestión está en el panel web |
| Sin sesión | Solo ve el inicio de sesión y el registro |

**Sesión segura.** El token se guarda en `SecureStorage`, que en Android usa el almacén cifrado del sistema. Al cerrar
sesión se borra y la app vuelve al acceso.

**Problema al escribir en el emulador.** Al llenar el correo con `adb` no se podía escribir el símbolo «@». Se resolvió
escapándolo en el comando (`\@`); no era un error de la app, sino del envío de teclas del emulador.

**Lección.** Probar el registro con datos reales reveló una diferencia entre dos bases que no se veía en el código.

**Estado:** corregido.

---

## Hoja 55 · cara B — Inicio de sesión, registro y roles (continuación)

**Reglas de validación del registro (las mismas que la web y el backend).**

| Campo | Regla |
|---|---|
| Nombres y apellidos | Solo letras (con tildes y ñ), espacios, apóstrofo o guion; de 2 a 120 caracteres |
| Teléfono | Celular `09` + 8 dígitos, o fijo `02` a `07` + 7 dígitos |
| Correo | Texto, `@`, dominio y una extensión de al menos 2 letras |
| Contraseña | De 8 a 72 caracteres, con al menos una letra y un número |
| Cédula | 10 dígitos con dígito verificador válido |

**Algoritmo de la cédula ecuatoriana (módulo 10).**

1. Los dos primeros dígitos son la provincia: deben estar entre 01 y 24, o ser 30 (ecuatorianos en el exterior).
2. El tercer dígito debe ser menor que 6 (personas naturales).
3. Se multiplican los nueve primeros dígitos alternando por 2 y por 1, empezando por 2.
4. Si un producto pasa de 9, se le resta 9.
5. Se suman los resultados.
6. El verificador es lo que falta para llegar a la siguiente decena: `(10 − suma mod 10) mod 10`.
7. Ese número debe ser igual al décimo dígito.

**La sesión guardada.** Al iniciar sesión, la app guarda un registro `SesionUsuario` con el token, la fecha de
vencimiento, el nombre, el correo, el teléfono, el documento y el rol. Se guarda como JSON en `SecureStorage` con la clave
`dec_sesion`; en Android ese almacén usa el **Keystore** del sistema, así que el token queda cifrado en el teléfono.

**Vencimiento.** La sesión se considera vigente solo si le queda más de un minuto. Si ya venció, se borra al leerla y la
app pide entrar de nuevo. Si el servidor responde 401 en cualquier ruta del turista, la app también cierra la sesión, así
nunca sigue enviando un token rechazado.

**Si el teléfono no deja guardar.** Algunos dispositivos o emuladores no tienen el almacén cifrado disponible. En ese
caso la sesión vale solo mientras la app está abierta y no se guarda en texto plano en ningún otro lugar.

**Sincronización con ms-identity.** Después de iniciar sesión o registrarse, si la cuenta es de un turista, la app llama
a `PUT /bff/v1/turistas/mi-cuenta` con nombres, apellidos, documento y teléfono. La llamada se hace en segundo plano y,
si falla, no afecta a la sesión: la reserva funciona igual con el correo de la cuenta. El personal (administrador u
operador) no se sincroniza como turista.

**Aviso para el personal.** Si entra un administrador u operador, el detalle muestra: «Entraste como administrador. La
gestión de atracciones y reservas se hace en el panel web; aquí reservas como cliente».

**Lección.** Las validaciones deben ser idénticas en todos los clientes; si la app aceptara algo que el servidor rechaza,
el usuario vería un error tarde y sin explicación clara.

---

## Hoja 56 · cara A — Modelos tolerantes, errores y cero datos inventados

**Concepto.** El principio de robustez dice: *sé estricto en lo que envías y tolerante en lo que recibes*. Un cliente que
falla porque el servidor agregó un campo nuevo rompe la compatibilidad hacia atrás (tema 7.5 del Reto 2).

**Situación encontrada.** El BFF devuelve los mismos datos con formas distintas según la ruta: el precio puede venir como
número o como `{ currency, total }`, las fotos como texto o como lista de objetos `{ url }`, y la lista como arreglo o
dentro de `{ data: [...] }`.

**Hallazgo M3-08 — Un campo inesperado rompía la lista completa.** Con una deserialización rígida, una sola atracción con
un campo distinto hacía fallar todo el catálogo. **Corrección:** cada modelo guarda el JSON completo con
`[JsonExtensionData]` y lee cada dato con la clase `JsonCampos`, que prueba varios nombres (`name` o `nombre`, `city` o
`ciudad`) y varias formas. Si un ítem está mal, se omite solo ese ítem y se muestran los demás.

**Errores del servidor.** El backend responde los errores con el formato **RFC 7807** (*Problem Details*): `type`, `title`,
`status`, `detail` y `code`. `ApiService` lee `detail` o `message` y lo muestra tal cual al usuario; por ejemplo, «Solo
quedan 3 cupos para las 09:00» cuando alguien pide más de lo disponible.

**Cero datos inventados.** La guía prohíbe los *mocks*. La app aplica esto en cada caso:

| Situación | Qué muestra la app |
|---|---|
| La API no responde | Mensaje del error y botón *Reintentar* |
| La lista llega vacía | «No hay servicios disponibles en este momento» |
| Una atracción no trae precio | «Precio no disponible» |
| Un turno no trae cupos | No se ofrece para reservar |
| El sondeo falla | Se conserva lo último que sí llegó del servidor |

**Tiempos máximos.** Las lecturas esperan como máximo 20 segundos y la creación de una reserva 45 segundos, porque pasa
por varios servicios (reserva, inventario, pago). Si se agota el tiempo, la app no asume que falló: muestra «Reintenta:
no se duplicará tu reserva», porque el reintento usa la misma `Idempotency-Key` (hoja 58).

**Validaciones locales.** Antes de enviar, la app valida la cédula, el teléfono, el correo y los datos de la tarjeta. Esto
evita llamadas inútiles, pero la última palabra siempre la tiene el servidor.

**Ejemplo real.** La ficha de una atracción trae el precio como `{ "currency": "USD", "total": 65 }` y la reserva trae
`total_price` como número. `JsonCampos.Numero` acepta las dos formas y devuelve 65 en ambos casos; si no encuentra ningún
valor, devuelve `null` y la pantalla muestra «Precio no disponible» en lugar de un cero que el usuario podría creer real.

**Lección.** Escribir los modelos de forma tolerante desde el principio evitó que la app se rompiera cuando se agregaron
atracciones nuevas con campos distintos, como «APK Descubre EC» y «Mobil Descubre EC».

**Estado:** corregido.

---

## Hoja 56 · cara B — Modelos tolerantes, errores y cero datos inventados (continuación)

**La clase `JsonCampos` en detalle.** Es una caja de herramientas de lectura que **nunca lanza excepciones**: si un dato
falta o tiene otro tipo, devuelve `null`.

| Función | Acepta | Ejemplo |
|---|---|---|
| `Texto` | Texto o número | `"Quito"` → «Quito»; `13` → «13» |
| `Numero` | Número, texto con símbolos u objeto | `45`, `"45.00"`, `"$1,250.50"`, `{ "total": 45 }` |
| `Logico` | Verdadero o falso | `can_cancel: false` |
| `Objeto` | Un objeto anidado | `attraction`, `user`, `destination` |
| `Dinero` | Un número | `40` → «US$ 40.00» |

Cuando el precio llega como objeto, `Numero` busca dentro, en este orden: `total`, `amount`, `adult`, `value`, `precio` y
`price`. Así sirve para las respuestas del BFF y para las de cualquier versión futura que cambie el nombre.

**Nombres alternativos que acepta cada modelo.**

| Dato | Nombres aceptados |
|---|---|
| Identificador de la reserva | `reservation_id`, `id` |
| Código | `code`, `codigo`, `reservation_code` |
| Estado | `status`, `estado` |
| Fecha y hora | `date` o `fecha`; `time` u `hora` |
| Personas | `ticket_count`, `tickets` |
| Total | `total_price`, `total` |

**Valores por defecto prudentes.** Si la reserva no dice si se puede cancelar, se asume que sí y el servidor decide; si
no trae estado, se muestra como confirmada; si trae `checked_in_at`, se marca como asistida. Ninguno de estos valores
inventa un precio ni un cupo: solo deciden qué botón mostrar.

**Errores que llegan del servidor y qué hace la app.**

| Código | Ejemplo | Reacción |
|---|---|---|
| 400 | Datos inválidos | Muestra el mensaje junto al formulario |
| 401 | Sesión vencida | Cierra la sesión y pide entrar de nuevo |
| 409 | Ya no hay cupos | Muestra el mensaje y vuelve a cargar los turnos |
| 0 (red) o 5xx | Servidor caído o lento | «Reintenta: no se duplicará tu reserva» |

**Formato RFC 7807 que devuelve el gateway.** Un error real se ve así: `type` (enlace al tipo de error), `title`
(«Servicio no disponible»), `status` (404), `detail` («La ruta … no es parte del contrato de este nodo»), `code`
(`NOT_FOUND`), `correlation_id` y `timestamp`. La app muestra el `detail`, que es el texto pensado para las personas.

**Lección.** La tolerancia al leer no significa aceptar cualquier cosa: significa no romper la pantalla por un dato ajeno
y nunca rellenar con un valor inventado.

---

## Hoja 57 · cara A — Catálogo y buscador igual al de la web

**Concepto.** La **consistencia entre canales** significa que un usuario que conoce la web reconozca la app sin aprender
nada nuevo: los mismos nombres, los mismos filtros y los mismos colores.

**Situación encontrada.** La primera versión del catálogo tenía solo una caja de texto para filtrar por nombre. La web, en
cambio, tiene un buscador con tres partes: «¿A dónde quieres ir?», la fecha y el número de personas.

**Hallazgo M3-09 — El buscador no era como el de la web.** **Implementación:**

1. **Destino:** caja de texto y botones rápidos con las ciudades reales del catálogo, ordenadas de la más frecuente a la
   menos frecuente (Quito, Cuenca, Riobamba, Baños de Agua Santa…). Las ciudades salen de los datos, no están escritas a
   mano.
2. **Fecha:** selector desde hoy hasta un año después; por defecto, mañana.
3. **Personas:** botones de menos y más, de 1 a 20, con el texto «1 persona» o «2 personas».
4. **Búsqueda sin tildes:** «banos» encuentra «Baños» y «galapagos» encuentra «Galápagos», porque se comparan los textos
   normalizados en minúsculas y sin acentos.

**Resultado de la búsqueda.** Debajo del buscador se muestra «33 experiencias disponibles» o, al filtrar, «5 de 33 para
“AP”». La fecha y las personas elegidas viajan al detalle, así que la reserva ya abre con esos datos.

**Tarjetas.** Cada atracción muestra la foto, el nombre, el operador, la ciudad, la duración, la calificación con el
número de reseñas, el precio «Desde US$ …» y las etiquetas «Nuevo» y «Cancelación gratis», igual que en la web.

**Catálogo en vivo.** La lista se actualiza deslizando hacia abajo (*pull-to-refresh*) y con un sondeo silencioso cada 12
segundos mientras la pantalla está abierta. Al salir de la pantalla, el sondeo se detiene para no gastar datos ni batería.

**Hallazgo M3-10 — Las fotos parpadeaban cada 12 segundos.** El sondeo volvía a llenar la lista aunque nada hubiera
cambiado, y todas las fotos se recargaban. **Corrección:** se calcula una *firma* del catálogo (el JSON de todos los
campos); si la firma es igual a la anterior, la lista en pantalla no se toca.

**Evidencia.** En el emulador, al escribir «APK» apareció la tarjeta «APK Descubre EC» con las etiquetas «Nuevo» y
«Cancelación gratis», Quito, 3 horas y «Desde US$ 20.00».

**Por qué se filtra en el teléfono.** El BFF no tiene una ruta de búsqueda por texto para el turista, y la guía prohíbe
crear rutas nuevas. Como el catálogo completo ya llega con `?limit=100`, filtrar en el teléfono es instantáneo y no
genera llamadas extra mientras el usuario escribe. Al tocar *Buscar*, la app cierra el teclado, igual que el envío del
formulario en la web.

**Lección.** Copiar el comportamiento de la web, y no solo su aspecto, es lo que hace que la app se sienta parte del mismo
sistema.

**Estado:** implementado.

---

## Hoja 57 · cara B — Catálogo y buscador igual al de la web (continuación)

**Cómo funciona la búsqueda sin tildes.**

1. El texto se recorta y se pasa a minúsculas.
2. Se normaliza en la forma **FormD** de Unicode, que separa cada letra de su tilde («ñ» pasa a ser «n» más una virgulilla).
3. Se eliminan los caracteres de tipo *marca sin espacio* (las tildes separadas).
4. Se hace lo mismo con el nombre, la ciudad y el operador de cada atracción, y se busca el texto dentro.

Así «baños», «Baños» y «banos» dan el mismo resultado, y lo mismo pasa con «Galápagos» o «Intiñan».

**De dónde salen los destinos sugeridos.** Se agrupan las atracciones por ciudad, se ordenan por cantidad (y por nombre
si empatan) y se toman las diez primeras. Si el catálogo cambia y aparece una ciudad nueva, el botón aparece solo. Si la
lista no cambió, los botones no se vuelven a dibujar.

**La firma del catálogo.** Se serializa en JSON cada atracción completa y se unen con «|». Si el texto resultante es igual
al anterior, la respuesta del sondeo se descarta sin tocar la pantalla. Comparar el JSON completo, y no solo la cantidad
de atracciones, detecta también un cambio de precio, de foto o de cupos.

**Sin peticiones solapadas.** Si un sondeo sigue esperando al servidor cuando llega el siguiente ciclo, el nuevo se salta.
Con una red lenta, esto evita acumular peticiones y que una respuesta vieja llegue después de una nueva.

**Pruebas de la búsqueda en el emulador.**

| Texto buscado | Resultado mostrado |
|---|---|
| (vacío) | «33 experiencias disponibles» |
| «A» | «32 de 33 para “A”» |
| «AP» | «5 de 33 para “AP”» |
| «APK» | La tarjeta de «APK Descubre EC» |

**Problema de la herramienta de prueba.** Al escribir «APK» de una sola vez con `adb`, el emulador perdía letras porque la
lista se redibujaba con cada tecla. Se resolvió enviando una letra por vez con una pausa. No es un problema para una
persona, que escribe mucho más despacio que el comando.

**Estados de la pantalla.**

| Estado | Qué ve el usuario |
|---|---|
| Cargando la primera vez | Indicador y «Cargando atracciones…» |
| Error de red | Mensaje del error y *Reintentar* |
| Búsqueda sin resultados | «Ninguna atracción coincide con tu búsqueda.» |
| Catálogo vacío | «No hay servicios disponibles en este momento.» |

**Lección.** Un filtro local es correcto mientras el catálogo sea pequeño; con miles de atracciones habría que pedir al
backend una ruta de búsqueda, y eso ya sería un cambio de contrato.

---

## Hoja 58 · cara A — Detalle, turnos en vivo y reserva idempotente

**Concepto.** Una operación es **idempotente** cuando repetirla da el mismo resultado que hacerla una vez. En una red móvil
una petición puede salir, crear la reserva y perder la respuesta; si el usuario vuelve a tocar *Reservar*, sin
idempotencia se crearían dos reservas y se cobraría dos veces.

**Pantalla de detalle.** Muestra la foto grande, el nombre, el operador, las reseñas, la ciudad, la duración, la política
de cancelación, la descripción, el punto de encuentro y lo que incluye. Debajo está el formulario *Reserva tu lugar*
dividido en pasos numerados: 1. fecha, 2. turno, 3. entradas por edad, 4. datos del titular y 5. forma de pago.

**Turnos en vivo.** Al elegir la fecha, la app pide `availability?date=` y muestra cada turno como un botón con su hora y
sus cupos, por ejemplo «09:00 · 30 cupos». Mientras el detalle está abierto, los cupos se actualizan cada 10 segundos.
Si otro cliente (la web o Booking) compra cupos, el teléfono lo ve sin recargar.

**Entradas por edad.** Adulto, niño, adulto mayor, estudiante e infante, con el precio de cada categoría tomado de la
API. Si el precio es 0 se muestra «Gratis». Cada categoría puede traer una nota; la de infantes dice «0–4 años, ocupan
cupo», para que el turista sepa antes de pagar que también cuentan en el aforo.

**Implementación de la idempotencia.**

1. Al tocar *Pagar*, la app genera una `Idempotency-Key` nueva (un `Guid`) **una sola vez por intento**.
2. La envía en la cabecera junto con el token del turista.
3. Si la respuesta se pierde y el usuario reintenta el mismo intento, se reutiliza la misma llave y el servidor devuelve
   la misma reserva en lugar de crear otra.
4. Mientras la petición está en curso, el botón se desactiva para evitar el doble toque.

**Sin carrito.** Cada reserva es un solo `POST` atómico con fecha, hora, cantidades, datos del titular y forma de pago. No
hay una lista de compras que pueda quedar a medias.

**Hallazgo M3-11 — Cupos reservados por los infantes.** Al probar una reserva con dos adultos y un infante, los cupos del
turno bajaron de 16 a 13. Se comprobó que es la regla del backend (el infante también ocupa un lugar en el vehículo) y que
la web hace lo mismo. **Decisión:** la app no la cambia; muestra el total de personas, infantes incluidos, antes de pagar.

**Evidencia.** La respuesta del servidor guardó `infant_count: 1` y la disponibilidad pasó de 16 a 13 en el mismo turno.

**Datos del titular.** El formulario se llena solo con el nombre, el correo, la cédula y el teléfono de la cuenta, pero se
pueden cambiar si la reserva es para otra persona. Al tocar *Pagar*, la app revisa que haya un turno elegido, que los
datos y la tarjeta sean válidos y que la política esté aceptada; si falta algo, muestra qué corregir y no envía nada.

**Lección.** La idempotencia se diseña en el cliente: la llave debe nacer cuando empieza el intento, no en cada envío.

**Estado:** implementado.

---

## Hoja 58 · cara B — Detalle, turnos en vivo y reserva idempotente (continuación)

**Ciclo de vida de la `Idempotency-Key`.**

| Momento | ¿Se crea una llave nueva? | Motivo |
|---|---|---|
| Se abre el detalle | Sí | Empieza un intento nuevo |
| Cambia la fecha o el turno | Sí | Es otra reserva distinta |
| Cambia la cantidad de entradas | Sí | Cambia el contenido de la reserva |
| Falla la red o el servidor (0 o 5xx) | **No** | El reintento debe ser el mismo intento |
| La reserva se crea bien | Sí | La siguiente será otra reserva |

La regla es: **misma reserva, misma llave; reserva distinta, llave nueva**. Si el contenido cambiara con la misma llave,
el servidor podría devolver una reserva vieja que ya no coincide con lo que el usuario eligió.

**Validaciones antes de enviar, en orden.**

1. Debe haber un turno elegido con cupos.
2. Debe ir al menos un adulto.
3. El total de personas no puede superar los cupos libres del turno.
4. Nombre y apellido del titular, celular válido (`09XXXXXXXX`), cédula o pasaporte y correo.
5. Las notas no pueden superar el máximo de caracteres.
6. Debe haber una forma de pago elegida; si es tarjeta, número válido (Luhn), vencimiento, CVV de 3 o 4 dígitos y titular.
7. La política de cancelación debe estar aceptada.

Si algo falla, se muestra el primer problema encontrado y no se envía nada.

**Lo que se envía al reservar.**

| Campo | Contenido |
|---|---|
| `date`, `time` | Fecha y hora del turno |
| `ticket_count` | Total de personas, infantes incluidos |
| `children`, `seniors`, `students`, `infants` | Cantidad por categoría, solo si es mayor que cero |
| `customer_name`, `customer_email`, `customer_phone`, `customer_document` | Datos del titular |
| `payment_method` | `TARJETA`, `TRANSFERENCIA` o `EN_SITIO` |
| `notes` y `card` | Solo si hay notas o si se paga con tarjeta |

**Respuestas tardías de los turnos.** Si el usuario cambia rápido de fecha, pueden llegar dos respuestas en desorden. Cada
consulta de turnos lleva un número de época; si llega una respuesta de una época anterior, se descarta.

**Conflicto por cupos (409).** Si mientras el usuario llenaba el formulario otra persona compró los últimos cupos, el
servidor responde 409. La app muestra el mensaje y vuelve a cargar los turnos para que se vea la disponibilidad real.

**Lección.** La idempotencia protege contra el doble cobro, y la época protege contra los datos viejos: las dos resuelven
problemas de redes móviles lentas.

---

## Hoja 59 · cara A — Formas de pago y checkout completo

**Concepto.** El **checkout** es el último paso de la compra: revisar el resumen, elegir cómo pagar y aceptar las
condiciones. Si el móvil ofrece menos que la web, el usuario siente que la app está incompleta.

**Situación encontrada.** La primera versión solo enviaba la reserva sin pago. Al compararla con la web faltaban las formas
de pago, las notas para el operador, la aceptación de la política y el botón con el monto.

**Hallazgo M3-12 — El checkout no tenía todo lo de la web.** **Implementación:** se revisó el checkout de la web y se
agregó cada elemento.

| Elemento de la web | Implementación en la app |
|---|---|
| Tarjeta de crédito o débito | Número, titular, vencimiento y CVV, con vista previa de la tarjeta |
| Transferencia bancaria | La reserva queda pendiente hasta que el administrador confirma el pago |
| Pago en el sitio | Se paga el día de la actividad |
| Notas para el operador | Texto libre enviado como `notes` |
| Aceptar la política de cancelación | Casilla obligatoria con el texto de la política de la atracción |
| Botón con el total | «Pagar US$ 40.00», calculado con los precios reales |

**Validación de la tarjeta.** La clase `Tarjeta` aplica el **algoritmo de Luhn** (el dígito de control de las tarjetas),
detecta la marca por los primeros dígitos (Visa, Mastercard, American Express, Diners) y valida que el vencimiento no esté
en el pasado. Al servidor solo se envía `card { brand, last4, holder, exp_month, exp_year }`: **nunca el número completo
ni el CVV**, igual que la web.

**Hallazgo M3-13 — La app se cerraba al escribir la tarjeta.** Android lanzaba `IllegalArgumentException: end should be <
than charSequence length`. La causa: la app reformateaba el número (agregaba espacios) mientras el usuario escribía, y el
cursor quedaba fuera del texto. **Corrección:** se dejó de reformatear el campo; el formato con espacios se muestra solo en
la vista previa de la tarjeta. Desde entonces no hubo más cierres.

**Evidencia de las pruebas.**

| Caso | Resultado |
|---|---|
| Tarjeta con número inválido | Rechazada en el teléfono, sin llamar al servidor |
| Tarjeta válida | Reserva `DEC-K34C4N` con pago `PAID` |
| Transferencia | Reserva `DEC-4GCJ6V`, pendiente de aprobación |
| Voucher de una transferencia | «¡Reserva registrada!» en lugar de «¡Reserva confirmada!» |

**Lección.** No se debe modificar el texto de un campo mientras el usuario escribe en él; el formato va en otra parte.

**Estado:** corregido.

---

## Hoja 59 · cara B — Formas de pago y checkout completo (continuación)

**Formas de pago tal como las muestra la app (las mismas tres de la web).**

| Clave | Nombre | Descripción mostrada | Estado de la reserva |
|---|---|---|---|
| `TARJETA` | Tarjeta de crédito o débito | Confirmación inmediata | Confirmada, pago `PAID` |
| `TRANSFERENCIA` | Transferencia bancaria | Pendiente hasta verificar el pago (máx. 24 h) | Pendiente |
| `EN_SITIO` | Pago en el punto de encuentro | Efectivo el día del tour | Pendiente de confirmación del operador |

**Algoritmo de Luhn paso a paso.** Con el número de prueba **4111 1111 1111 1111**:

1. Se toman los dígitos de derecha a izquierda.
2. Se duplica uno sí y uno no, empezando por el segundo desde la derecha.
3. Si un duplicado pasa de 9, se le resta 9.
4. Se suman todos los dígitos: el número es válido si la suma es múltiplo de 10.
5. Además, la tarjeta debe tener entre 13 y 19 dígitos.

En el ejemplo, los ocho dígitos duplicados suman 4 × 2 + 7 × 2 = 22 y los otros ocho suman 8: el total es 30, múltiplo de
10, así que el número es válido. Si se cambia un solo dígito, la suma deja de ser múltiplo de 10 y la app lo rechaza.

**Marca por los primeros dígitos.**

| Empieza con | Marca |
|---|---|
| 4 | VISA |
| 51 a 55, o 22 a 27 | Mastercard |
| 34 o 37 | American Express |
| 36, 38 o 300 a 305 | Diners Club |

**Otras validaciones de la tarjeta.** El vencimiento se escribe como MM/AA y no puede estar en el pasado; el CVV tiene 3 o
4 dígitos; el titular solo puede tener letras, como aparece impreso en la tarjeta.

**Seguridad del pago (PCI-DSS).** La norma PCI-DSS prohíbe guardar el CVV y exige proteger el número completo. La app
solo envía `brand`, `last4` (los 4 últimos dígitos), `holder`, `exp_month` y `exp_year`. Después de una reserva exitosa,
la app borra el CVV de la memoria. En el proyecto el pago es simulado, igual que en la web, pero se diseñó como si fuera
real.

**Vista previa.** Una tarjeta dibujada muestra el número agrupado de 4 en 4; el formato va ahí, no en el campo (M3-13).

**Voucher.** Con tarjeta dice «¡Reserva confirmada!»; con los otros dos métodos, «¡Reserva registrada!».

**Lección.** Copiar exactamente las formas de pago de la web evitó que el backend recibiera un valor que no conoce; el BFF
solo acepta esas tres claves.

---

## Hoja 60 · cara A — Mis Reservas, cancelación y voucher QR

**Concepto.** El **postventa** también es parte de la integración: el usuario debe poder ver sus reservas, sin importar si
las compró en la web, en el teléfono o en Booking, y cancelarlas con las mismas reglas en todos los canales.

**Mis Reservas.** Lista cada reserva con la foto, la atracción, la fecha y la hora en zona de Ecuador, las personas, el
total, el origen («Comprada en Descubre EC» o «Comprada en Booking») y una etiqueta de color según el estado: confirmada,
pendiente de pago, cancelada o asistida.

**Hallazgo M3-14 — Mis Reservas tardaba en abrir.** Cada vez que se abría la pantalla la lista empezaba vacía y esperaba al
servidor. Se midió el servidor y respondía en 135 a 450 ms, así que la demora era de la app. **Corrección:**
`MisReservasViewModel` se volvió único para toda la app y se **precarga** en segundo plano cada vez que se abre el
catálogo. Al abrir la pantalla se muestra al instante la última lista y se actualiza sola. Si cambia la cuenta, la lista
vieja se descarta.

**Regla de cancelación de 24 horas.** El backend solo acepta cancelar con reembolso si faltan 24 horas o más para la
actividad. La app calcula la misma regla con la hora de Ecuador (UTC−5) para **no ofrecer un botón que va a fallar**:

| Situación | Qué muestra la app |
|---|---|
| Faltan 24 h o más | Botón *Cancelar reserva* |
| Faltan menos de 24 h | «Ya no se puede cancelar: faltan menos de 24 h» |
| Comprada en Booking | «Se cancela desde Booking» |
| Ya cancelada o asistida | Sin botón |

Aun así, la decisión final es del servidor: si rechaza, la app muestra su mensaje.

**Sondeos viejos.** Después de cancelar, la lista se refresca de inmediato. Para que una respuesta de un sondeo anterior no
devuelva el estado viejo, cada carga lleva un número de época (`_epoca`) y se descartan las respuestas de épocas pasadas.

**Voucher con QR.** Al terminar una reserva se abre el voucher con el código real de la reserva, por ejemplo `DEC-K34C4N`,
y un QR con el texto `BOOKING-RESERVA:DEC-K34C4N`, generado en el teléfono con QRCoder. El operador puede escanearlo en el
check-in. El voucher se puede volver a abrir desde Mis Reservas.

**Evidencia.** Se canceló una reserva de prueba: el pago pasó a `REFUNDED` y los cupos volvieron al turno. Las reservas
`DEC-MSCDLH`, `DEC-4GCJ6V` y `DEC-K34C4N` quedaron canceladas al final de las pruebas.

**Cerrar sesión.** Desde Mis Reservas el usuario puede cerrar sesión: se borra el token cifrado, se vacía la lista de
reservas en memoria y la app vuelve a la pantalla de acceso, así otra persona que use el mismo teléfono no ve nada.

**Lección.** Medir antes de optimizar: el servidor era rápido; lo lento era volver a pedir la lista cada vez.

**Estado:** corregido.

---

## Hoja 60 · cara B — Mis Reservas, cancelación y voucher QR (continuación)

**Cómo funciona la época en Mis Reservas.**

1. La pantalla guarda un número `_epoca` que empieza en 0.
2. Cada carga anota la época con la que empezó.
3. Al cancelar o al refrescar a mano, la época sube.
4. Cuando llega una respuesta, si su época ya no es la actual, se descarta.

Sin esto podía pasar lo siguiente: un sondeo sale con la reserva confirmada, el usuario cancela, y el sondeo viejo llega
después y vuelve a pintar «Confirmada».

**Pasos de una cancelación.**

1. Se toca *Cancelar reserva* (solo visible si faltan 24 horas o más).
2. Aparece el diálogo «¿Cancelar esta reserva?» con el código, la atracción, la fecha, las personas y el aviso «Con 24 h
   o más de anticipación se reembolsa el 100 % de lo pagado».
3. Si se confirma, la app envía `POST …/cancel` con una `Idempotency-Key` nueva y el motivo «Cancelada por el turista
   desde la app móvil».
4. Se muestra «Reserva cancelada» y se vuelve a cargar la lista para ver lo que registró el servidor.

**Ejemplo de la regla de 24 horas.** Para una salida el 4 de diciembre a las 09:00 (hora de Ecuador), el botón aparece
hasta el 3 de diciembre a las 09:00. La app convierte la fecha y la hora de la reserva a la zona UTC−5 y la compara con la
hora actual en UTC, así no depende de la zona horaria configurada en el teléfono.

**Colores de los estados.**

| Estado | Texto | Color |
|---|---|---|
| Confirmada | «Confirmada» | Verde (éxito) |
| Pendiente | «Pendiente de pago» | Ámbar (aviso) |
| Cancelada | «Cancelada» | Rojo (peligro) |
| Asistida | «Asistida» | Azul (información) |

**Orden y cuentas.** Las reservas se muestran de la más lejana a la más cercana en el tiempo. La lista recuerda de qué
cuenta es: si otra persona inicia sesión en el mismo teléfono, la lista anterior se borra antes de mostrar nada.

**El voucher.** El QR se genera con QRCoder con el texto `BOOKING-RESERVA:<código>`, nivel de corrección de errores **Q**
(se puede leer aunque falte cerca de un 25 % de la imagen) y se convierte en PNG dentro del teléfono. No se llama a
ningún servicio externo.

**Sesión vencida en Mis Reservas.** Si el servidor responde 401, se detiene el sondeo, se vacía la lista y se muestra «Tu
sesión venció. Inicia sesión de nuevo».

**Lección.** El cliente puede anticipar una regla del servidor para dar mejores mensajes, pero nunca reemplazarla.

---

## Hoja 61 · cara A — Diseño visual: logo, iconos y diálogos propios

**Concepto.** El **sistema de diseño** es el conjunto de colores, tipografías, espacios y componentes que se repiten en
todo el producto. Reutilizarlo hace que la app se vea como parte de Descubre EC y no como una plantilla genérica.

**Situación encontrada.** La primera versión usaba los colores y controles por defecto de MAUI: botones morados, avisos
nativos de Android y el icono del robot de .NET.

**Implementación del sistema de diseño de la web.**

| Elemento | Implementación |
|---|---|
| Colores | `Colors.xaml` con los tokens de la web: verde petróleo, ámbar para pagar y fondos arena |
| Tipografía | Poppins incluida en la app, igual que en la web |
| Iconos | Más de 80 iconos SVG de Lucide, la misma familia que usa la web |
| Logo | El de `favicon.svg` de la web, convertido en icono de la app y en pantalla de arranque |
| Campos de texto | Se quitó la línea inferior que Android agrega por defecto, para que se vean como en la web |
| Cultura | `es-EC`: fechas como «martes 1 de diciembre 2026» y dinero como «US$ 40.00» |

**Diálogos propios.** Los avisos nativos de Android (`DisplayAlert`) no se pueden diseñar. Se creó `DialogoPage`, una
**hoja inferior** con los colores del sistema, y dos atajos: `Dialogo.ConfirmarAsync` para preguntas de sí o no (por
ejemplo, «¿Cancelar la reserva?») y `Dialogo.AvisarAsync` para mensajes.

**Hallazgo M3-15 — Se veían los botones de otra pantalla detrás del diálogo.** El diálogo respetaba la *zona segura* de
Android y dejaba una franja abajo por donde se veían los botones de la pantalla anterior. **Corrección:** el diálogo usa
`SafeAreaEdges = SafeAreaEdges.None` para cubrir toda la pantalla y un margen inferior de 40 puntos para que sus botones no
queden debajo de la barra de navegación del teléfono.

**Hallazgo M3-16 — Error de compilación por un nombre repetido.** Un método auxiliar llamado `Color` chocaba con el tipo
`Color` de MAUI. **Corrección:** se renombró a `Recurso`, que además describe mejor lo que hace (leer un recurso de color).

**Accesibilidad.** Cada botón con icono tiene una descripción (por ejemplo «Una persona más») que lee el lector de pantalla,
y los botones tienen al menos 48 puntos de alto para tocarlos con el dedo.

**Evidencia.** Las capturas del emulador muestran el detalle de «APK Descubre EC» con el encabezado verde, la tarjeta
blanca, los turnos como botones redondeados y el botón ámbar «Pagar US$ 40.00».

**Lección.** Reutilizar los tokens de la web fue más rápido que diseñar desde cero y garantizó que ambos canales se vean
iguales.

**Estado:** corregido.

---

## Hoja 61 · cara B — Diseño visual: logo, iconos y diálogos propios (continuación)

**Paleta de colores (los mismos tokens de la web).**

| Token | Color | Uso |
|---|---|---|
| `Primary` | #0F766E | Encabezados, botones principales y turno elegido |
| `PrimaryStrong` | #0B4F4A | Textos destacados sobre fondos claros |
| `Secondary` | #14B8A6 | Detalles y acentos |
| `Cta` | #F59E0B | Botón de pagar y la palabra «EC» del logo |
| `Fondo` | #FAF7F2 | Fondo arena de las pantallas |
| `Superficie` | #FFFFFF | Tarjetas |
| `Texto` | #1C2B2A | Texto principal |
| `Borde` | #E2DACE | Bordes de tarjetas y campos |
| `Exito` / `Aviso` | #15803D / #B45309 | Mensajes de éxito y de advertencia |

**Tipos de diálogo.** `DialogoPage` tiene tres tipos: **Info** (avisos generales), **Éxito** (por ejemplo «Reserva
cancelada») y **Peligro** (acciones que no se pueden deshacer, como cancelar). Cada tipo cambia el icono y el color del
botón principal. El diseño copia el modal de la web en móviles: una hoja que sube desde abajo, con esquinas redondeadas y
el fondo oscurecido.

**Cómo se hizo el icono de la app.** Del logo de la web (`favicon.svg`) se generaron tres archivos SVG:

| Archivo | Uso |
|---|---|
| `appicon.svg` | Fondo del icono |
| `appiconfg.svg` | Figura del icono (Android la recorta en círculo o cuadrado según el teléfono) |
| `splash.svg` | Pantalla de arranque mientras carga .NET |

MAUI convierte esos SVG en las imágenes PNG de cada densidad de pantalla al compilar, así que el logo se ve nítido en
cualquier teléfono.

**Pantalla de inicio.** Fondo verde petróleo, el logo de 96 puntos, el texto «Descubre» en blanco y «EC» en ámbar con la
fuente Poppins, y un indicador de carga mientras se decide a dónde ir.

**Quitar la línea de Android.** Android dibuja una línea de color debajo de cada campo. Como la app pone los campos dentro
de un borde propio (como la web), esa línea se veía doble. En `MauiProgram` se agregó un ajuste a los *handlers* de
`Entry`, `DatePicker` y `Picker` que vuelve transparente esa línea.

**Iconos.** Se usaron más de 80 iconos de Lucide en SVG (calendario, reloj, ubicación, tarjeta, banco, efectivo, candado,
etc.). Son los mismos de la web, así que una persona reconoce la función de cada botón en los dos canales.

**Lección.** Un diálogo propio parece un detalle, pero es lo que más se nota: los avisos nativos rompían el estilo en el
momento más delicado, cuando el usuario confirma un pago o una cancelación.

---

## Hoja 62 · cara A — Rendimiento: imágenes y consultas

**Concepto.** En un teléfono, el rendimiento depende sobre todo de **cuántos bytes se descargan**. Una foto pensada para una
pantalla de computadora gasta datos móviles y hace que la lista se sienta lenta, aunque el servidor responda rápido.

**Situación encontrada.** Las fotos de las atracciones se mostraban lentas y la lista tardaba en llenarse.

**Hallazgo M3-17 — Fotos de tamaño completo en tarjetas pequeñas.** Cada tarjeta descargaba la foto original, de unos 220 KB,
para mostrarla en un espacio de pocos centímetros. **Corrección:** el backend ya tenía variantes en formato WebP con el
parámetro `?w=` en la ruta `/media/` (lo usa la web). La app pide:

| Lugar | Variante | Peso aproximado |
|---|---|---|
| Tarjeta del catálogo y Mis Reservas | `?w=480` | 13 KB |
| Foto grande del detalle | `?w=960` | 48 KB |
| Antes de la corrección | original | 216 KB |

La función `JsonCampos.FotoAncho(url, ancho)` agrega el parámetro solo a las fotos del propio sistema; una URL externa se
deja igual para no romperla. La descarga por tarjeta bajó **unas 16 veces**.

**Consultas al servidor.** Se revisó si Mis Reservas era lento por una consulta mal hecha. Con la medición de tiempos se
vio que el servidor respondía en 135 a 450 ms; el problema era de la app (hoja 60). No hizo falta cambiar el backend, lo
que además respetó la regla de la guía.

**Sondeos que no gastan.** Los tres sondeos (catálogo cada 12 s, Mis Reservas cada 12 s y turnos cada 10 s) se detienen en
`OnDisappearing`, no se solapan (si una petición sigue en curso, el siguiente ciclo se salta) y no redibujan si los datos
no cambiaron (hoja 57).

**Tamaño del APK.** El APK firmado de Release pesa unos 31 MB. Incluye el runtime de .NET; es normal en MAUI.

**Evidencia.** En el emulador Pixel 8 el catálogo de 33 atracciones se llenó con fotos en pocos segundos después de iniciar
sesión, y al reabrir Mis Reservas la lista apareció al instante.

**Por qué WebP.** El formato WebP comprime mejor que JPEG con la misma calidad visible, y Android lo muestra de forma nativa
desde hace años. Como el servidor ya generaba las variantes para la web, la app solo tuvo que pedirlas con el ancho
adecuado a cada pantalla. Pedir 480 píxeles para una tarjeta que ocupa unos 360 puntos deja margen para pantallas de alta
densidad sin descargar de más.

**Caché del teléfono.** MAUI guarda en caché las imágenes ya descargadas, así que al volver al catálogo las fotos no se
piden otra vez. Junto con la firma del catálogo (hoja 57), esto hace que el sondeo cada 12 segundos casi no gaste datos.

**Lección.** Antes de pedir un servidor más rápido hay que revisar el peso de lo que se descarga; aquí la mejora vino del
cliente y de una opción que el backend ya ofrecía.

**Estado:** corregido.

---

## Hoja 62 · cara B — Rendimiento: imágenes y consultas (continuación)

**Mediciones reales de una foto (Cotopaxi).**

| Variante pedida | Bytes descargados | Comparado con el original |
|---|---|---|
| Original | 215 725 | 100 % |
| `?w=960` (detalle) | 47 626 | 22 % |
| `?w=480` (tarjetas) | 13 404 | 6 % |

**Qué significa para el usuario.** Con 33 atracciones en el catálogo, cargar todas las fotos originales costaría unos
**7,1 MB**; con la variante de 480 píxeles cuesta unos **0,44 MB**. En un plan de datos móviles de Ecuador, la diferencia
se nota en la factura y en el tiempo de espera.

**Cómo se decide si se agrega `?w=`.** `JsonCampos.FotoAncho` revisa la URL: si es una foto del propio sistema (ruta
`/media/` de la API de la tienda) agrega el ancho; si es una URL externa o ya trae parámetros, la deja igual. Así nunca se
rompe una imagen que no admite ese parámetro.

**Datos del sondeo.** El catálogo completo pesa unos 106 KB. Gracias a la firma (hoja 57), esa respuesta solo provoca un
redibujado cuando algo cambió; las fotos, que son lo pesado, no se vuelven a pedir porque ya están en la caché.

**Tiempos medidos del servidor.**

| Ruta | Tiempo |
|---|---|
| Mis Reservas | 135 a 450 ms |
| Catálogo completo (`limit=100`) | Unos 4 s en la primera llamada después de encender Azure, luego menos |
| Disponibilidad de un turno | Menos de 1 s |

La primera llamada después de encender las apps es más lenta porque los contenedores recién arrancan («arranque en
frío»); las siguientes ya son rápidas.

**Cómo se midió.** Con `curl` se pidió la misma foto tres veces (sin parámetro, con `?w=960` y con `?w=480`) y se anotó
el tamaño descargado (`size_download`). Medir antes y después permite decir cuánto mejoró, no solo que «carga más rápido».

**Consumo de los sondeos.**

| Sondeo | Intervalo | Qué pide | Cuándo se detiene |
|---|---|---|---|
| Catálogo | 12 s | Lista completa (106 KB) | Al salir del catálogo |
| Mis Reservas | 12 s | Reservas del turista | Al salir de la pantalla o si la sesión vence |
| Turnos | 10 s | Cupos de la fecha elegida | Al salir del detalle |

**Lo que no se optimizó y por qué.** El APK pesa unos 31 MB porque incluye el runtime de .NET. Se podría reducir con
recorte agresivo de código (*trimming*), pero eso puede romper la lectura de JSON por reflexión; para una entrega de
pruebas se priorizó la estabilidad.

**Lección.** Las optimizaciones con más efecto fueron las más simples: pedir menos bytes y no volver a pedir lo que no
cambió.

---

## Hoja 63 · cara A — Migración de Azure y control de costos

**Concepto.** En la nube se paga por el tiempo que los servicios están encendidos. Un **Container App** apagado no cobra
cómputo, pero conserva su configuración, su imagen y su URL.

**Situación encontrada.** El 28 de noviembre la suscripción *Azure for Students* quedó **deshabilitada**: el crédito se
agotó (US$ 94 en noviembre, con 14 aplicaciones encendidas día y noche, unos US$ 3,50 diarios). El backend dejó de
responder justo en la semana de pruebas de la app.

**Hallazgo M3-18 — Redespliegue en una cuenta nueva sin perder datos.** **Corrección:**

1. Se creó una suscripción de prueba nueva (US$ 200 por 30 días) con el mismo grupo, entorno y región (Chile Central).
2. Se ejecutó el script de despliegue con `COPIAR_DATOS=false`. Sin esa opción, el script habría copiado los datos de la
   tienda encima de los esquemas `ms_*` de los microservicios, que ya estaban en Supabase.
3. Se creó un registro de imágenes con nombre nuevo, porque el anterior seguía reservado.
4. La URL nueva del gateway quedó en `ApiConfig.cs` de la app y en la CSP de la web (`vercel.json`); también se cambió la
   variable `VITE_BFF_URL` en Vercel.

**Hallazgo M3-19 — La web bloqueaba el gateway nuevo.** La política de seguridad de contenido (CSP) solo permitía la URL
vieja. **Corrección:** se agregó la nueva URL en `vercel.json` y se verificó que la web cargara las 32 atracciones.

**Encender y apagar.** Se usa la API REST de Azure con `/start` y `/stop` sobre cada app. Así se apagan cuando no hay
pruebas y se encienden en uno o dos minutos sin cambiar la URL.

| Fecha | Acción |
|---|---|
| 28-nov | Apagadas después del redespliegue |
| 30-nov | Encendidas para la prueba con Booking; se creó «APK Descubre EC» |
| 2-dic | Apagadas |
| 3-dic | Encendidas; se creó «Mobil Descubre EC» |

**Costos medidos.** Entre el 28 de noviembre y el 8 de diciembre se gastaron **US$ 24,86** de los US$ 200. Encendidas, las
14 apps cuestan unos US$ 3,80 por día; apagadas, solo centavos.

**Seguridad del despliegue.** El archivo `deploy/azure/.env`, que contiene las contraseñas de la base y las llaves, está
excluido de git y nunca se subió a GitHub. Los archivos temporales que creó la CLI de Vercel (con un token) se borraron
antes de hacer commit.

**Lección.** Hay que vigilar el crédito desde el primer día y apagar lo que no se usa. Además, guardar la URL en un solo
archivo de configuración permitió migrar sin tocar el código de la app.

**Estado:** corregido.

---

## Hoja 63 · cara B — Migración de Azure y control de costos (continuación)

**Gasto diario medido en la cuenta nueva (Cost Management de Azure).**

| Día | US$ | Situación |
|---|---|---|
| 28-nov | 0,05 | Despliegue y apagado |
| 29-nov | 0,17 | Apagadas |
| 30-nov | 0,53 | Encendidas parte del día |
| 1-dic | 1,64 | Encendidas |
| 2-dic | 3,07 | Encendidas y luego apagadas |
| 3-dic | 1,81 | Encendidas de nuevo |
| 4 al 7-dic | 3,80 por día | Encendidas todo el día |
| 8-dic | 2,41 | Parcial (día en curso) |
| **Total** | **24,86** | De US$ 200 |

**Proyección.** Si las 14 apps quedan encendidas hasta el 28 de diciembre, fecha en que vence la prueba, se gastarían unos
US$ 76 más: en total, cerca de US$ 101, dentro del crédito. Aun así conviene apagarlas cuando no hay pruebas, porque el
crédito de prueba vence con la fecha y no se puede recuperar.

**Las 14 apps del grupo de recursos.**

| Tipo | Apps | Acceso |
|---|---|---|
| Entrada | `descubre-gateway` | Público (único con ingreso externo) |
| BFF | `descubre-bff` | Interno |
| Microservicios | location, catalog, review, pricing, inventory, coupon, order, booking, payment, refund, invoicing, identity | Internos |

**Cómo se encienden y apagan.** Para cada app se llama a la API de administración de Azure:
`POST …/containerApps/<app>/start` (o `/stop`) con la versión `2024-03-01`. Después se revisa con
`az containerapp list` que todas digan `Running` o `Stopped`, y se prueba `GET /api/v3/health`, que debe responder 200
con todas las dependencias en UP.

**Por qué `COPIAR_DATOS=false`.** El script de despliegue, la primera vez, copia los datos de la tienda a los esquemas de
los microservicios. En la cuenta nueva la base de datos era la misma (Supabase no se movió), así que copiar otra vez
habría sobrescrito las reservas y los cupos reales con los datos iniciales.

**Qué es la CSP.** La *Content Security Policy* es una cabecera que le dice al navegador a qué servidores puede llamar la
página. Es una defensa contra la inyección de scripts: aunque alguien lograra meter código, el navegador no lo dejaría
enviar datos a otro dominio. Por eso, al cambiar la URL del gateway, la web dejó de funcionar hasta agregarla.

**Lección.** Medir el costo por día permitió decidir con datos cuándo apagar, en lugar de esperar a que el crédito se
acabe otra vez.

---

## Hoja 64 · cara A — Pruebas en el emulador y con Booking

**Concepto.** Una prueba **E2E** (*de extremo a extremo*) recorre el flujo como lo haría el usuario real, desde la pantalla
hasta la base de datos, y verifica el resultado en los otros sistemas.

**Entorno de prueba.** Emulador Android **Pixel 8**, controlado con `adb` y `uiautomator` para tocar, escribir y leer la
pantalla; capturas de cada paso. El APK probado es el mismo que se entrega:
`bin\Release\net10.0-android\publish\ec.descubre.sociomobileapp-Signed.apk`.

**Casos ejecutados.**

| N.º | Caso | Resultado |
|---|---|---|
| 1 | Crear una cuenta nueva | Cuenta `DEC-USR-25` sincronizada con ms-identity |
| 2 | Iniciar sesión y reabrir la app con la sesión guardada | Entra directo al catálogo |
| 3 | Catálogo completo | 33 experiencias |
| 4 | Buscar «APK» | Aparece «APK Descubre EC» |
| 5 | Reservar con transferencia | `DEC-4GCJ6V`, pendiente |
| 6 | Tarjeta inválida | Rechazada en el teléfono |
| 7 | Tarjeta válida | `DEC-K34C4N`, pago `PAID` |
| 8 | Reserva con infante | `infant_count: 1`, cupos de 16 a 13 |
| 9 | Cancelar con más de 24 h | `REFUNDED` y los cupos vuelven |
| 10 | Turnos en vivo en el detalle | «09:00 · 30 cupos», actualizados cada 10 s |

**Atracciones pedidas por Booking.** Booking Central pidió a cada socio crear atracciones de prueba con una capacidad
distinta por integrante; a este proyecto le correspondieron **30 cupos**. Se crearon por el mismo camino que usa el panel
web (BFF con la cuenta de administrador), no directamente en la base de datos:

| Atracción | Fecha | Capacidad | Horarios |
|---|---|---|---|
| APK Descubre EC | 30-nov | 30 por salida | 09:00 y 14:00 |
| Mobil Descubre EC | 3-dic | 30 por salida | 09:00 y 14:00 |

Se verificaron en la API de Booking: `GET /api/v3/atracciones/{id}` respondió 200 y la disponibilidad mostró 30 de 30
cupos en cada horario.

**Hallazgo M3-20 — Booking veía «This Container App is stopped».** Paúl probó la URL nueva mientras Azure estaba apagado y
recibió un 404 de Azure. **Corrección:** se encendieron las 14 apps, se confirmó el estado *Running* y el ingreso externo
del gateway, y se le avisó con un mensaje que incluía la URL y el identificador de la atracción.

**Lección.** Antes de cada prueba con otro equipo hay que confirmar que el nodo está encendido y avisarle.

**Estado:** corregido.

---

## Hoja 64 · cara B — Pruebas en el emulador y con Booking (continuación)

**Herramienta de prueba en el emulador.** Se escribió un pequeño programa en Python que usa `adb` para manejar el
emulador:

| Acción | Comando de Android usado |
|---|---|
| Leer la pantalla | `uiautomator dump` (lista de textos y posiciones) |
| Tocar un botón | `input tap x y` |
| Escribir | `input text` |
| Desplazar | `input swipe` |
| Captura | `screencap`, reducida para revisarla |

**Problemas de la herramienta y su solución.**

| Problema | Causa | Solución |
|---|---|---|
| A veces leía una pantalla vieja | `uiautomator` falla durante las animaciones | Reintentar y borrar la copia anterior |
| No se podía guardar en `/sdcard` | Tras un arranque en frío no estaba montada | Usar `/data/local/tmp` |
| `adb` decía *unauthorized* | El servidor de `adb` quedó colgado | Reiniciar el servidor de `adb` |
| Pantalla negra en todo el emulador | Se reinició con otra opción de GPU | Volver a los parámetros originales |
| Se perdían letras al escribir | La lista se redibujaba con cada tecla | Enviar una letra por vez |

**Verificación del lado de Booking.** Además de la app, se probaron con `curl` las rutas que usa Booking, con la URL nueva:

| Ruta | Respuesta |
|---|---|
| `GET /api/v3/health` | 200, todas las dependencias en UP |
| `GET /api/v3/atracciones` | 200, 34 atracciones con paginación |
| `GET /api/v3/atracciones/{id}` | 200 para APK y Mobil |
| `GET /api/v3/atracciones/{id}/disponibilidad?fecha=` | 200, 30 de 30 cupos por turno |

**Hallazgo — nombre de ruta equivocado en la prueba.** Al probar la disponibilidad con `/availability` el gateway respondió
404 «no es parte del contrato de este nodo». La ruta del contrato v3 es `/disponibilidad?fecha=`; `/availability?date=` es
la del BFF. No era un error del sistema, sino de la prueba, y confirma que el gateway rechaza lo que no está en el
contrato.

**Cómo se crearon las atracciones de Booking.** Se inició sesión con la cuenta de administrador y se envió
`POST /bff/v1/atracciones` con los datos, el precio, los horarios 09:00 y 14:00 y `capacity_per_slot: 30`. El BFF crea la
atracción como borrador en ms-catalog, guarda las tarifas en ms-pricing y los horarios en ms-inventory, y como la hizo un
administrador la publica. Si algún paso falla, borra la atracción para no dejarla a medias.

**Lección.** Probar la app sin probar al socio deja la integración a medias: hay que verificar los dos lados.

---

## Hoja 65 · cara A — Pendientes, lecciones y firma

**Pendientes.**

| ID | Pendiente | Plan |
|---|---|---|
| M3-P1 | Probar el APK en un celular real | Instalar el APK firmado y repetir la lista de casos de la hoja 64 |
| M3-P2 | Aprobar la reserva `DEC-P58738` por transferencia | Desde el panel web del administrador |
| M3-P3 | Versión para iOS | MAUI lo permite, pero se necesita una Mac y una cuenta de Apple |
| M3-P4 | Despublicar «APK Descubre EC» cuando Booking ya no la use | Desde el panel web |
| M3-P5 | Apagar Azure al terminar las pruebas | `/stop` en las 14 apps; el crédito vence a fines de diciembre |

**Resumen de hallazgos de la parte móvil.**

| Estado | Cantidad | Códigos |
|---|---|---|
| Corregidos o implementados | 18 | M3-02 a M3-10 y M3-12 a M3-20 |
| Decisiones registradas | 2 | M3-01 (sin administración) y M3-11 (cupo del infante) |
| Total | 20 | M3-01 a M3-20 |
| Críticos abiertos | 0 | — |

**Conclusiones.**

1. **Una app es un cliente más del contrato.** Se hizo una aplicación completa sin cambiar una sola línea del backend; todo
   lo que se necesitó (paginación, fotos livianas, idempotencia) ya existía en las APIs.
2. **Los secretos no viajan en el teléfono.** Por eso la app usa el token del turista y no la llave de Booking.
3. **Ser tolerante al recibir** evitó que la app fallara con atracciones nuevas o campos distintos.
4. **Medir antes de corregir:** la lentitud de Mis Reservas y de las fotos estaba en el cliente, no en el servidor.
5. **La nube cuesta mientras está encendida:** controlar el crédito fue tan importante como el código.

**Lo que haría diferente.** Comparar la app con la web pantalla por pantalla desde el primer día y programar alertas de
presupuesto en Azure desde el inicio.

**Estado final (8-dic-2026).** App entregada y probada, código en GitHub, dos atracciones de 30 cupos publicadas y
US$ 24,86 gastados del crédito de Azure.

| Firma del estudiante | Fecha |
|---|---|
| | 8-dic-2026 |

---

## Hoja 65 · cara B — Pendientes, lecciones y firma (continuación)

**Relación con los temas del Reto 2 (semanas 7 a 11).**

| Tema | Cómo se aplicó en la app |
|---|---|
| 7. Contratos y compatibilidad | Solo rutas existentes; modelos tolerantes; ningún cambio al contrato v3 |
| 8. Gateway y BFF | La app entra por el gateway y usa el BFF; los microservicios siguen internos |
| 9. Pruebas | 10 casos de extremo a extremo en el emulador y verificación de Booking con `curl` |
| 10. Observabilidad | `X-Correlation-Id` en cada petición y medición de tiempos y costos |
| 11. Seguridad | Token del turista, `SecureStorage`, sin la llave de Booking en el APK, PCI-DSS en la tarjeta |

**Lista de entrega revisada.**

| Ítem | Estado |
|---|---|
| Código fuente en GitHub (`SocioMobileApp/`) | Listo |
| README con rutas, pantallas, roles y cómo compilar | Listo |
| APK firmado de Release | Listo |
| Pruebas en el emulador | Listas (hoja 64) |
| Atracciones pedidas por Booking | Listas (APK y Mobil, 30 cupos) |
| Backend encendido para las pruebas | Encendido; apagar al terminar |
| Prueba en un celular real | Pendiente (M3-P1) |

**Riesgos que quedan.**

1. **El crédito de prueba vence** alrededor del 28 de diciembre: después, el backend en Azure deja de funcionar aunque
   sobre saldo. Habrá que decidir con el docente si se migra a otra cuenta.
2. **Dos bases de usuarios** (tienda y ms-identity): se sincronizan al iniciar sesión, pero un cambio de datos hecho
   solo en una no pasa a la otra hasta el siguiente inicio de sesión.
3. **El APK está firmado con una llave de desarrollo**: sirve para instalar a mano, pero no para publicar en Google Play.

**Reflexión final.** La parte móvil confirmó lo aprendido en el Reto 2: cuando el contrato está bien definido, agregar un
cliente nuevo no obliga a cambiar el servidor. Todo lo que la app necesitó ya existía; el trabajo estuvo en leerlo bien,
en proteger al usuario de las fallas de la red y en cuidar el costo de la nube.

**Próximos pasos sugeridos.**

1. Probar el APK en un celular real y anotar los resultados en este registro.
2. Agregar alertas de presupuesto en Azure.
3. Si el proyecto continúa, publicar en una tienda con una llave de firma propia y preparar la versión para iOS.

