# OpenFX

OpenFX ahora tiene dos frentes, pero el recomendado para continuar la migración es el cliente web:

- `src/OpenFX.Presentation.Web`: cliente principal en ASP.NET Core con panel web, API local y vista fullscreen de proyección.
- `src/OpenFX.Presentation.Wpf`: cliente heredado en WPF, conservado como referencia mientras termina la migración.

## Estado del refactor

La migración web ya incluye:

- host web compilable dentro de la solución;
- API para canciones, servicios, biblias, media y ajustes de proyección;
- shell web en `wwwroot` para operar el sistema desde navegador local;
- CRUD web de canciones;
- CRUD web de media por ruta local;
- control web de preview/live y vista fullscreen en `live.html`;
- gestión web de presets/temas de proyección;
- reordenamiento y edición de ítems del servicio desde la web;
- extracción de `ProjectionSettingsService` fuera de WPF para reutilizarlo desde múltiples clientes.

## Ejecutar

Cliente web recomendado:

```powershell
dotnet run --project src\OpenFX.Presentation.Web\OpenFX.Presentation.Web.csproj
```

Cliente WPF heredado:

```powershell
dotnet run --project src\OpenFX.Presentation.Wpf\OpenFX.Presentation.Wpf.csproj
```
