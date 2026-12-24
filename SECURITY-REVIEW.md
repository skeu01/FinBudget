# Revisión de seguridad

- **Fecha:** 2026-12-24
- **Alcance:** frontend, backend y dependencias declaradas en el repositorio.
- **Resultado:** no se confirmaron vulnerabilidades explotables de alta confianza en el código de la aplicación. La auditoría de npm sí encontró dependencias frontend en versiones afectadas por avisos publicados.
- **Validación:** `npm audit --omit=dev --json`; revisión del uso de Axios y de la imagen frontend. No se realizaron pruebas de explotación contra servicios.
- **Límite:** los avisos de dependencias confirman versiones afectadas, no que cada condición de explotación ocurra en este despliegue. El frontend configurado construye los assets en una etapa Node separada y publica contenido estático con Nginx. La API usa una base URL `/api/v1`; el aviso de Axios sobre `allowAbsoluteUrls` describe una condición distinta (base URL compuesta solo por `/`).

| # | Severity | File | Lines | Vulnerability | Confidence |
|---|----------|------|-------|---------------|------------|
| 1 | 🔴 CRITICAL | [frontend/package-lock.json](frontend/package-lock.json#L3279) | 3279 | Vite 7.3.7: ejecución remota de código si el servidor de desarrollo queda expuesto a la red ([GHSA-p4f5-76q4-ffq7](https://github.com/advisories/GHSA-p4f5-76q4-ffq7)); el contenedor de producción sirve assets estáticos mediante Nginx, por lo que no se confirmó exposición de ese servidor en producción. | 10/10 |
| 2 | 🟠 HIGH | [frontend/package-lock.json](frontend/package-lock.json#L1775) | 1775 | Axios 1.20.0: contaminación de prototipo en `unsubscribe` puede provocar una excepción no controlada al limpiar la señal de `fetch` ([GHSA-6746-99mh-37fc](https://github.com/advisories/GHSA-6746-99mh-37fc)). | 10/10 |
| 3 | 🟠 HIGH | [frontend/package-lock.json](frontend/package-lock.json#L2169) | 2169 | `follow-redirects` 1.16.1: ciertos arrays `sensitiveHeaders` de otro realm se descartan y credenciales personalizadas pueden seguir redirecciones ([GHSA-mrwp-f3q8-3g9p](https://github.com/advisories/GHSA-mrwp-f3q8-3g9p)). | 10/10 |
| 4 | 🟡 MEDIUM | [frontend/package-lock.json](frontend/package-lock.json#L1775) | 1775 | Axios 1.20.0: posible bypass de `allowAbsoluteUrls` con una base URL formada solo por `/` ([GHSA-26pv-57r2-4g6r](https://github.com/advisories/GHSA-26pv-57r2-4g6r)); el cliente de esta aplicación usa `/api/v1`, así que no se verificó la condición descrita. | 10/10 |

## Backend

La revisión no identificó un hallazgo explotable de alta confianza en el código backend. NuGet Audit está habilitado; esta revisión no reportó avisos NuGet concretos.

## Recomendaciones

1. Actualizar Axios, `follow-redirects` y Vite a versiones corregidas y volver a ejecutar la auditoría de dependencias.
2. No exponer el servidor Vite de desarrollo en redes no confiables.
3. Repetir el análisis de dependencias en CI para detectar nuevos avisos.
