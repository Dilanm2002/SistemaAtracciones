# Despliegue

![Despliegue en Azure con desplegar.sh](img/10-despliegue.svg)

## Dónde corre cada parte

| Parte | Dónde | Cómo se despliega |
|---|---|---|
| Gateway, BFF y 12 microservicios | Azure Container Apps (Chile Central), entorno `descubre-env` | `bash deploy/azure/desplegar.sh` |
| Base de datos | Supabase (PostgreSQL), un esquema `ms_*` por servicio | Cada servicio aplica sus migraciones SQL al arrancar |
| Web (React) y API de la tienda (login, registro y fotos) | Vercel | Automático con cada push a `main` |
| App móvil | APK de Android (.NET MAUI) | Se compila desde `SocioMobileApp/` |

## Qué hace `desplegar.sh`

1. **Lee `deploy/azure/.env`** (fuera de git) y revisa que estén las variables obligatorias y que las claves tengan el
   largo mínimo. Si falta `SERVICIOS_TOKEN`, lo genera y lo guarda.
2. **Construye una sola imagen Docker** con todos los servicios.
3. **La sube al registro de Azure (ACR)** con la etiqueta `<commit>-<fecha>`. Si la subida falla, reintenta hasta 5 veces.
4. **Crea el entorno** si no existe. Usa el modo WorkloadProfiles porque permite jobs y puertos gRPC.
5. **Copia los datos de la tienda** a los esquemas de los microservicios, **solo la primera vez**. La copia corre como job
   dentro de Azure. Al redesplegar se usa `COPIAR_DATOS=false` para no pisar reservas, pagos ni facturas.
6. **Crea o actualiza las 14 apps**, cada una con 0,25 vCPU, 0,5 GiB y 1 réplica.
   - Los secretos se pasan como `secretref:`.
   - Solo el gateway tiene ingreso externo.
   - pricing, inventory, order y booking abren además su puerto gRPC interno (50044, 50045, 50047 y 50048).
7. **Espera a que `/api/v3/health` responda UP** y corre la prueba de humo (una compra real por la saga).

El script se puede volver a correr: si un comando de Azure falla por la red, lo reintenta.

## Conexiones a la base

El Session pooler gratuito de Supabase admite unas 15 conexiones:

- 1 conexión por servicio.
- 2 en catálogo, inventario y reservas, que son los más usados.
- `ms-identity` suelta la suya cuando queda inactivo.

## Encender y apagar

Apagadas, las apps no cobran cómputo. Para apagar o encender cada app:

```bash
az rest --method post --url "https://management.azure.com/subscriptions/<sub>/resourceGroups/<grupo>/providers/Microsoft.App/containerApps/<app>/stop?api-version=2024-03-01"
# …/start para encender
```

Si las apps están apagadas, Booking recibe «This Container App is stopped». Hay que encenderlas antes de cada prueba con
Booking.

## Costo

| Dato | Valor |
|---|---|
| Cuenta | Prueba de Azure, US$ 200 de crédito |
| Gasto con todo encendido | ≈ US$ 3,80 por día |
| Usado al 3-dic-2026 | US$ 24,86 |

## Dónde está el código

Los enlaces abren el archivo en el repositorio.

| Archivo | Qué hay ahí |
|---|---|
| [desplegar.sh](../deploy/azure/desplegar.sh) | Script de despliegue completo |
| [.env.example](../deploy/azure/.env.example) | Variables que hay que llenar |
| [Dockerfile](../microservicios/Dockerfile) | Imagen única de los servicios |
| [migrar-desde-tienda.js](../microservicios/scripts/migrar-desde-tienda.js) | Copia inicial de datos (job de Azure) |
| [prueba-humo.js](../microservicios/scripts/prueba-humo.js) | Prueba de humo al final del despliegue |
| [vercel.json](../backend/vercel.json) | Despliegue de la API de la tienda en Vercel |
| [vercel.json](../frontend/vercel.json) | Despliegue de la web en Vercel |
| [ci.yml](../.github/workflows/ci.yml) | Pruebas antes de desplegar |
