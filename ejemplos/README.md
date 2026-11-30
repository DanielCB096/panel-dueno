# Ejemplos

Reportes ficticios para probar la interfaz sin abrir POSale, Centro Fit ni
Taller:

- `taller.json`: verde, licencia con cliente y respaldo verificado de ayer.
- `posale.json`: ámbar, prueba por vencer y respaldo de hace 5 días.
- `centrofit.json`: rojo, sin respaldo de SQL Server.

Los datos son inventados; no incluyen clientes, ventas ni rutas reales.

```powershell
dotnet run --project src/PanelDueno -- "C:\proyectos\panel-dueno\ejemplos"
```
