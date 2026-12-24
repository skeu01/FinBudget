# Revisión de seguridad

- **Fecha:** 2026-12-24
- **Alcance:** frontend, backend y dependencias declaradas en el repositorio.
- **Resultado inicial:** no se confirmaron vulnerabilidades explotables de alta confianza en el código de la aplicación. La auditoría de npm sí encontró dependencias frontend en versiones afectadas por avisos publicados.
- **Validación:** `npm audit --omit=dev --json`; revisión del uso de Axios y de la imagen frontend. No se realizaron pruebas de explotación contra servicios.
- **Límite:** los avisos de dependencias confirman versiones afectadas, no que cada condición de explotación ocurra en este despliegue. El frontend configurado construye los assets en una etapa Node separada y publica contenido estático con Nginx. La API usa una base URL `/api/v1`; el aviso de Axios sobre `allowAbsoluteUrls` describe una condición distinta (base URL compuesta solo por `/`).

## Hallazgos identificados en el análisis inicial

| # | Severity | File | Lines | Vulnerability | Confidence |
|---|----------|------|-------|---------------|------------|
| 1 | 🔴 CRITICAL | [frontend/package-lock.json](frontend/package-lock.json#L3262) | 3262 | Vite 7.3.7: ejecución remota de código si el servidor de desarrollo queda expuesto a la red ([GHSA-p4f5-76q4-ffq7](https://github.com/advisories/GHSA-p4f5-76q4-ffq7)); el contenedor de producción sirve assets estáticos mediante Nginx, por lo que no se confirmó exposición de ese servidor en producción. | 10/10 |
| 2 | 🟠 HIGH | [frontend/package-lock.json](frontend/package-lock.json#L1782) | 1782 | Axios 1.20.0: contaminación de prototipo en `unsubscribe` puede provocar una excepción no controlada al limpiar la señal de `fetch` ([GHSA-6746-99mh-37fc](https://github.com/advisories/GHSA-6746-99mh-37fc)). | 10/10 |
| 3 | 🟠 HIGH | [frontend/package-lock.json](frontend/package-lock.json#L2175) | 2175 | `follow-redirects` 1.16.1: ciertos arrays `sensitiveHeaders` de otro realm se descartan y credenciales personalizadas pueden seguir redirecciones ([GHSA-mrwp-f3q8-3g9p](https://github.com/advisories/GHSA-mrwp-f3q8-3g9p)). | 10/10 |
| 4 | 🟡 MEDIUM | [frontend/package-lock.json](frontend/package-lock.json#L1782) | 1782 | Axios 1.20.0: posible bypass de `allowAbsoluteUrls` con una base URL formada solo por `/` ([GHSA-26pv-57r2-4g6r](https://github.com/advisories/GHSA-26pv-57r2-4g6r)); el cliente de esta aplicación usa `/api/v1`, así que no se verificó la condición descrita. | 10/10 |

## Estado tras remediación (2026-12-24)

Se actualizaron en `frontend/package-lock.json` Axios a 1.23.0, `follow-redirects` a 1.16.3 y Vite a 7.3.8. Se fijaron `glob` 15.0.10 y `minimatch` 11.0.22 mediante overrides de `@vue/test-utils` para resolver los avisos moderados de desarrollo. `npm audit` y `npm audit --omit=dev` no reportan vulnerabilidades.

La compilación frontend y las pruebas (5 archivos, 8 pruebas) pasan. Compose ya no genera un certificado autofirmado y se detiene con un error claro si faltan `certs/tls.crt` o `certs/tls.key`; el despliegue debe proporcionar un certificado confiable por sus clientes.

## Backend

La revisión no identificó un hallazgo explotable de alta confianza en el código backend. `dotnet list package --vulnerable --include-transitive` tampoco reportó paquetes NuGet vulnerables.

## Recomendaciones

1. Proporcionar y renovar un certificado confiable en cada despliegue.
2. No exponer el servidor Vite de desarrollo en redes no confiables.
3. Repetir el análisis completo de dependencias en CI para detectar nuevos avisos.
