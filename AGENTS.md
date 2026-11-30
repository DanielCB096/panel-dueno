# AGENTS.md — Panel del dueño

## Reglas

- Responde y documenta en **español (México)**. Código en inglés.
- Rama por tarea (`feat/`, `fix/`, `docs/`); no trabajes sobre `main` sin
  necesidad.
- **Solo lectura.** El panel no abre SQLite, SQL Server, APIs de producto ni
  escribe en carpetas de producto.
- No muestres ventas, socios, caja, clientes, folios de licencia, cadenas de
  conexión, claves ni rutas internas.
- Un archivo ausente, inválido o viejo se muestra **gris**, nunca verde.
- No agregues nube, cuentas, telemetría, LAN ni acciones de escritura sin un ADR
  en SistemaMaestro.
- El contrato de salud vive en `third_party/sistema-maestro-core` (submódulo);
  no lo dupliques aquí.
- Agregar un producto exige sumarlo a `PanelLoader.KnownProducts` y a sus pruebas.
- Antes de commit: `dotnet test PanelDueno.slnx -c Release` y
  `dotnet build src/PanelDueno/PanelDueno.csproj -c Release` en verde.

## Estructura

- `src/PanelDueno.Logic`: reglas y lectura; sin WPF.
- `src/PanelDueno`: ventana WPF y presentación.
- `tests/PanelDueno.Tests`: pruebas de la lógica.
- `ejemplos`: reportes ficticios; nunca datos reales.

## Estado

0.2.0 — POSale, Centro Fit, Taller y Estilo Maestro. Pendiente MSI, icono, firma y piloto.
