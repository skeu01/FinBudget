# FinBudget — frontend

Aplicación Vue 3 + TypeScript para las finanzas familiares. Usa Composition API, Pinia, Vue Router, Axios y Tailwind CSS.

## Desarrollo

1. Inicia la API ASP.NET Core en HTTPS.
2. Copia `.env.example` a `.env.local` y configura `VITE_PROXY_TARGET` con el origen HTTPS de la API (por ejemplo, `https://localhost:7001`).
3. Ejecuta:

   ```powershell
   npm.cmd install
   npm.cmd run dev
   ```

La aplicación estará disponible en `http://127.0.0.1:5173`. Vite reenvía `/api` a la API para evitar configurar CORS durante el desarrollo. La API debe admitir cookies seguras en `localhost` para renovar la sesión.

## Verificación y build

```powershell
npm.cmd test
npm.cmd run typecheck
npm.cmd run build
```

Las pruebas Vitest cubren autenticación, registro de gastos, presupuestos, gastos recurrentes y carga/revisión OCR.

## Docker y HTTPS

Compose sirve la aplicación mediante HTTPS en `https://localhost:8081` por defecto. El contenedor genera un certificado autofirmado para desarrollo en `certs/`; el navegador mostrará una advertencia de confianza. Sustituye `certs/tls.crt` y `certs/tls.key` por un certificado válido para el dominio antes de desplegar públicamente.

La API solo es accesible desde la red interna de Docker y Nginx reenvía `/api` por HTTPS al navegador. No publiques directamente el puerto de la API.

En producción, sirve el contenido de `dist/` detrás de un servidor HTTPS y configura `/api` para apuntar a la API. `VITE_API_BASE_URL` permite establecer una ruta base distinta durante la compilación.

## Vistas

- Inicio de sesión y registro
- Resumen financiero del hogar
- Gastos e ingresos
- Gastos recurrentes mensuales, trimestrales, semestrales y anuales
- Presupuestos por mes
- Lectura OCR de tickets e importación de gastos con artículos estructurados y cantidades
- Perfil, hogar y categorías
