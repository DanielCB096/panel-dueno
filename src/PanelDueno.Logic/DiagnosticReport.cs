using System.Text;

namespace PanelDueno.Logic;

/// <summary>
/// Texto para pegar en un correo de soporte. No incluye clientes, folios de
/// licencia, rutas ni datos del negocio: solo el estado técnico.
/// </summary>
public static class DiagnosticReport
{
    public static string Build(PanelSnapshot snapshot)
    {
        var text = new StringBuilder();
        text.AppendLine("Panel del dueño · diagnóstico");
        text.AppendLine($"Generado: {snapshot.GeneratedAt.ToLocalTime():yyyy-MM-dd HH:mm}");
        text.AppendLine($"Estado general: {snapshot.OverallTitle} — {snapshot.OverallDetail}");
        text.AppendLine();

        foreach (var product in snapshot.Products)
        {
            text.AppendLine(product.Name);
            text.AppendLine($"  Versión: {product.Version}");
            text.AppendLine($"  Esquema: {product.Schema}");
            text.AppendLine($"  Licencia: {OnlyLevel(product)}");
            text.AppendLine($"  Respaldo: {product.BackupText}");
            text.AppendLine($"  Estado: {product.Evaluation.Title} — {product.Evaluation.Detail}");
            text.AppendLine($"  Avisos: {product.Report?.Warnings.Count ?? 0}");
            if (product.Error is { Length: > 0 })
            {
                text.AppendLine("  Error: no se pudo leer el archivo de estado.");
            }
            text.AppendLine();
        }

        text.AppendLine("Solo lectura: el panel no abre bases de datos ni usa internet.");
        return text.ToString();
    }

    private static string OnlyLevel(ProductHealth product)
    {
        if (product.Report?.License is not { } license) return "Sin información";
        return string.IsNullOrWhiteSpace(license.Level) ? "Sin información" : license.Level;
    }
}
