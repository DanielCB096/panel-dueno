# Panel del dueño

App de escritorio Windows, **de solo lectura**, que muestra en una sola pantalla
el estado de POSale, Centro Fit, Taller & Servicio Express y Estilo Maestro.

No abre bases de datos, no llama a las APIs de los productos y no usa internet.
Solo lee los reportes `health.json` que cada producto publica en:

```text
%ProgramData%\SistemaMaestro\health\
├── posale.json
├── centrofit.json
├── taller.json
└── estilo.json
```

## Qué muestra

- Semáforo global en lenguaje humano: “Todo en orden”, “Revisa esto”,
  “Requiere atención” o “Sin información”.
- Una tarjeta por producto con versión, esquema, licencia y último respaldo.
- Si el respaldo fue **verificado**, no solo generado.
- Avisos y qué hacer, en pasos concretos.
- Botón **Copiar diagnóstico**: texto para soporte sin clientes, folios, rutas
  ni datos del negocio.
- Botón **Paquete de soporte**: ZIP con la salud saneada de cada producto,
  diagnóstico y datos del equipo; se guarda en `Escritorio\SistemaMaestro-soporte`.

## Reglas del semáforo

| Estado | Cuándo |
|---|---|
| 🟢 Verde | Licencia vigente y respaldo verificado hace 3 días o menos |
| 🟡 Ámbar | Prueba por vencer, soporte vencido, respaldo de 4 a 7 días o avisos |
| 🔴 Rojo | Licencia inválida o prueba vencida, sin respaldo o respaldo no verificado o de más de 7 días |
| ⚪ Gris | Producto sin publicar, archivo inválido o con más de 24 horas |

Un archivo viejo nunca se muestra como verde: si un producto lleva más de 24
horas sin publicar, su tarjeta pasa a gris.

## Uso

```powershell
# Compilar y probar
dotnet test PanelDueno.slnx -c Release

# Ejecutar con la carpeta común
dotnet run --project src/PanelDueno

# Ejecutar con una carpeta de ejemplos o de soporte
dotnet run --project src/PanelDueno -- "C:\ruta\a\reportes"
```

La ventana recuerda la última carpeta elegida en
`%LocalAppData%\PanelDueno\config.json`. El botón **Elegir carpeta…** permite
apuntar a otra instalación; **Actualizar** relee los archivos (también se
refresca cada 60 segundos y al volver a la ventana).

## Instalaciones con rutas propias

Si un producto guarda su reporte fuera de la carpeta común, se registra en
`instances.json` dentro de la misma carpeta:

```json
{
  "instances": [
    { "product": "taller", "path": "D:\\talleres\\sucursal-1\\health.json" }
  ]
}
```

## Publicar un ejecutable

```powershell
./publicar.ps1
```

Genera `artifacts\publish\PanelDueno.exe`, autocontenido para Windows x64.

## Estructura

```text
src/PanelDueno.Logic   lectura, tarjetas, semáforo global y diagnóstico
src/PanelDueno         ventana WPF
tests/                 pruebas de la lógica (sin interfaz)
third_party/           SistemaMaestro.Core 0.4.0 (submódulo)
ejemplos/              reportes ficticios para probar la interfaz
```

## Estado

**0.3.0** — cuatro productos y paquete de soporte saneado (ZIP).
Pendiente: instalador MSI, icono, firma de código y piloto con 3 dueños.

## Privacidad

El panel solo lee los campos del contrato de salud. No muestra ventas, socios,
caja, cadenas de conexión ni claves. El diagnóstico copiado excluye clientes,
folios de licencia y rutas locales.
