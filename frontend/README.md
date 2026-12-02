# WCV: Frontend

Interfaz de administración del tenant: alta de credenciales de socios (UC01) y listado (UC02).

React 19 + TypeScript + Vite, con Tailwind CSS v4 y componentes de shadcn/ui (Base UI).

## Ejecutar

Requiere el backend corriendo (ver el [README principal](../README.md)).

```bash
npm install
npm run dev
```

La app queda en `http://localhost:5173`. El puerto es fijo (`strictPort`) porque es el origen
que el backend permite por CORS.

## Configuración

| Variable | Default (`.env.development`) | Uso |
|---|---|---|
| `VITE_API_URL` | `http://localhost:5064` | URL base de la API |

## Estructura

```text
src/api/          tipos del contrato de la API y cliente HTTP (manejo de 400 / 409 / 500)
src/components/   pantallas: listado, alta y resultado
src/components/ui componentes de shadcn/ui
src/lib/          formato de fechas y etiquetas de estado
```

## Decisiones

- **Las reglas de validación viven en el backend.** El formulario muestra los errores que devuelve
  la API para cada campo, para no tener dos copias de las mismas reglas.
- **El DNI se normaliza antes de enviarlo**: se quitan puntos y espacios, porque la API solo acepta dígitos.
- **La navegación es un estado en `App.tsx`**, sin router: son tres vistas y no hay URLs que compartir.