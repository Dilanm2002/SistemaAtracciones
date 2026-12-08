# Registro RDA3 — App móvil .NET MAUI · Descubre EC · v1.0

> **Antes de copiar:** continúa el cuaderno del Reto 2 (hojas 1–50). Cada `## Hoja N` es una página completa del cuaderno
> universitario. Cada tema sigue el mismo orden de las auditorías:
> **concepto → situación encontrada → hallazgo → corrección o implementación → evidencia → lección → estado**.

---

# RDA3 — Aplicación móvil del turista

## Hoja 51 — Portada e índice de la parte móvil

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

## Hoja 52 — Requisitos de la guía y decisiones iniciales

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

## Hoja 53 — Arquitectura interna de la app (MVVM y Shell)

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
`SesionService` son únicos para toda la app (*singleton*), igual que `MisReservasViewModel`, para que la lista de reservas
se conserve al ir y volver. Los demás ViewModels se crean nuevos en cada visita.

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

## Hoja 54 — Integración con el backend: BFF y no `/api/v3`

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

## Hoja 55 — Inicio de sesión, registro y roles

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

## Hoja 56 — Modelos tolerantes, errores y cero datos inventados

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
por varios servicios (reserva, inventario, pago). Si se agota el tiempo, la app no asume que falló: recarga Mis Reservas
para ver si la reserva se creó.

**Validaciones locales.** Antes de enviar, la app valida la cédula, el teléfono, el correo y los datos de la tarjeta. Esto
evita llamadas inútiles, pero la última palabra siempre la tiene el servidor.

**Ejemplo real.** La ficha de una atracción trae el precio como `{ "currency": "USD", "total": 65 }` y la reserva trae
`total_price` como número. `JsonCampos.Numero` acepta las dos formas y devuelve 65 en ambos casos; si no encuentra ningún
valor, devuelve `null` y la pantalla muestra «Precio no disponible» en lugar de un cero que el usuario podría creer real.

**Lección.** Escribir los modelos de forma tolerante desde el principio evitó que la app se rompiera cuando se agregaron
atracciones nuevas con campos distintos, como «APK Descubre EC» y «Mobil Descubre EC».

**Estado:** corregido.

---

## Hoja 57 — Catálogo y buscador igual al de la web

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

## Hoja 58 — Detalle, turnos en vivo y reserva idempotente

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

## Hoja 59 — Formas de pago y checkout completo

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

## Hoja 60 — Mis Reservas, cancelación y voucher QR

**Concepto.** El **postventa** también es parte de la integración: el usuario debe poder ver sus reservas, sin importar si
las compró en la web, en el teléfono o en Booking, y cancelarlas con las mismas reglas en todos los canales.

**Mis Reservas.** Lista cada reserva con la foto, la atracción, la fecha y la hora en zona de Ecuador, las personas, el
total, el origen («Comprada en Descubre EC» o «Comprada en Booking») y una etiqueta de color según el estado: confirmada,
pendiente de pago, cancelada o asistida.

**Hallazgo M3-14 — Mis Reservas tardaba en abrir.** Cada vez que se abría la pantalla la lista empezaba vacía y esperaba al
servidor. Se midió el servidor y respondía en 135 a 450 ms, así que la demora era de la app. **Corrección:**
`MisReservasViewModel` se volvió único para toda la app y se **precarga** al iniciar sesión. Al abrir la pantalla se
muestra al instante la última lista y se actualiza en segundo plano. Si cambia la cuenta, la lista vieja se descarta.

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

## Hoja 61 — Diseño visual: logo, iconos y diálogos propios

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

## Hoja 62 — Rendimiento: imágenes y consultas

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

## Hoja 63 — Migración de Azure y control de costos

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

## Hoja 64 — Pruebas en el emulador y con Booking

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

## Hoja 65 — Pendientes, lecciones y firma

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
