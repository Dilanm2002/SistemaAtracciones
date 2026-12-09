# Pruebas

![Pruebas: tres capas y el coeficiente Kappa](img/08-pruebas.svg)

## Qué se prueba

| Capa | Casos | Qué cubre | Dónde |
|---|---:|---|---|
| Unitarias | 250 | Reglas de negocio, gateway, BFF (mapper), saga y política de cancelación | `microservicios/*/test`, `backend`, `frontend/tests` |
| Integración | 242 | Los 12 microservicios y la tienda, contra bases PostgreSQL de prueba en Docker | `microservicios/*/test/*.spec.ts` |
| E2E de la API | 35 | Casos contra el gateway; cada uno declara si debe **aceptarse** o **rechazarse** | `pruebas/ejecutar-pruebas.mjs` |
| E2E en el navegador | 65 | La web en iPhone SE, iPhone 13, Pixel 5 e iPad Mini (Playwright y axe) | `frontend` |
| **Total** | **592** | | |

Pruebas de integración destacadas de la saga (`ms-booking/test/saga.spec.ts`):

- **Reserva completa:** crea la reserva con los 7 microservicios reales y cada uno queda con su parte (cupos, orden, pago,
  factura y eventos).
- **Idempotencia:** la misma clave devuelve la misma reserva; la misma clave con otro cuerpo devuelve 409.
- **Sin cupos:** responde `409 OUT_OF_STOCK` y no queda nada creado.
- **Compensación:** si `ms-payment` se cae a mitad, responde 503, devuelve los cupos y la orden queda CANCELADA.
- **Cancelación:** reembolsa, anula la factura y devuelve los cupos. Repetirla responde igual.

## Kappa de Cohen

`node pruebas/ejecutar-pruebas.mjs` corre las tres capas y mide cuánto coincide lo obtenido con lo esperado:

κ = (po − pe) / (1 − pe), donde *po* es la coincidencia observada y *pe* la que se esperaría por azar. Se interpreta con
la escala de Landis y Koch: más de 0,80 es «casi perfecta».

| Fecha | Dónde | Casos | κ | Nota |
|---|---|---:|---:|---|
| 15-nov-2026 | Todo local | 592 | **1,000** | Todos los casos coinciden |
| 28-nov-2026 | E2E contra Azure | 592 | **0,730** | 23 pruebas de la saga no pudieron abrir el puerto gRPC local (`EACCES 0.0.0.0:50244`, puerto reservado por Windows): es un problema del equipo donde corrió, no del sistema. El E2E de la API dio κ = 0,954. |

Cada corrida deja su reporte, con la matriz de confusión, en `pruebas/reportes/`. Esa carpeta no se sube a git: se genera
al correr el script.

## Integración continua (GitHub Actions)

`.github/workflows/ci.yml` corre en cada push a `main` y en cada pull request:

| Trabajo | Qué hace |
|---|---|
| Backend | lint, revisión de tipos, jest, build, `npm audit` |
| Base de datos | PostgreSQL 16: migraciones, datos de ejemplo, verificación del modelo, E2E y validación del OpenAPI |
| Frontend | lint, pruebas, build, `npm audit` |
| Frontend móvil | Playwright en 4 dispositivos, accesibilidad con axe, presupuesto de peso |
| Secretos | gitleaks sobre todo el historial |
| CodeQL | Análisis estático de seguridad |
| Dependencias | Revisión de dependencias en los pull requests |

**Prueba de humo en la nube:** `microservicios/scripts/prueba-humo.js` corre al final de cada despliegue y hace una compra
real por la saga contra el contrato v3.

## Dónde está el código

Los enlaces abren el archivo en el repositorio.

| Archivo | Qué hay ahí |
|---|---|
| [ejecutar-pruebas.mjs](../pruebas/ejecutar-pruebas.mjs) | Corre las tres capas y calcula Kappa |
| [saga.spec.ts](../microservicios/ms-booking/test/saga.spec.ts) | Integración de la saga con los 7 servicios |
| [politica.spec.ts](../microservicios/ms-booking/test/politica.spec.ts) | Regla de cancelación de 24 h |
| [gateway.spec.ts](../microservicios/gateway/test/gateway.spec.ts) | Pruebas del gateway |
| [mapper.spec.ts](../microservicios/bff-web/test/mapper.spec.ts) | Pruebas del BFF |
| [contract-coverage.spec.ts](../backend/src/contract-coverage.spec.ts) | Cobertura del contrato |
| [prueba-humo.js](../microservicios/scripts/prueba-humo.js) | Prueba de humo en la nube |
| [ci.yml](../.github/workflows/ci.yml) | Integración continua |
| [PRUEBAS-QA.md](../docs/PRUEBAS-QA.md) | Plan de pruebas completo |
