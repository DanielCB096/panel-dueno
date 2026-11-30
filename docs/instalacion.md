# Instalación del panel

## Requisitos

- Windows 10 u 11, 64 bits.
- No requiere .NET instalado si se usa el paquete autocontenido.

## Instalar

1. Ejecutar `publicar.ps1` en la PC de desarrollo.
2. Copiar la carpeta `artifacts\publish` al equipo del dueño, por ejemplo:
   `C:\Program Files\PanelDueno\` (requiere permisos de administrador) o
   `C:\PanelDueno\`.
3. Crear un acceso directo a `PanelDueno.exe` en el escritorio.
4. Abrir el panel. Debe mostrar los productos que ya publicaron su estado.

## Comprobar que un producto publica

Cada producto escribe en:

```text
%ProgramData%\SistemaMaestro\health\{producto}.json
```

Pasos:

1. Abrir el producto (POSale, Centro Fit o Taller).
2. Confirmar que el archivo existe y tiene fecha reciente.
3. Abrir el panel y pulsar **Actualizar**.

Si el archivo no aparece, el producto sigue funcionando: el panel lo muestra en
gris. Revisar permisos de escritura sobre `%ProgramData%\SistemaMaestro\health`.

## Rutas personalizadas

Si un producto está en otra carpeta, agregar `instances.json` junto a los demás
reportes:

```json
{
  "instances": [
    { "product": "centrofit", "path": "D:\\CentroFit\\health.json" }
  ]
}
```

## Desinstalar

Cerrar el panel y borrar su carpeta. Opcionalmente borrar
`%LocalAppData%\PanelDueno\config.json` y
`%ProgramData%\SistemaMaestro\health` (este último es compartido con los
productos; no se debe borrar si se quieren conservar los reportes).

## Soporte

El botón **Copiar diagnóstico** genera un texto sin datos del negocio para
enviar por correo o WhatsApp. No sustituye el respaldo.
