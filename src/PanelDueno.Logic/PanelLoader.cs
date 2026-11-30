using SistemaMaestro.Core.Health;

namespace PanelDueno.Logic;

public sealed record ProductHealth(
    string Product,
    string Name,
    HealthReport? Report,
    HealthPanelEvaluation Evaluation,
    string? Error)
{
    public bool HasReport => Report is not null;

    public string Version => Report?.AppVersion ?? "—";

    public string Schema => Report is { SchemaVersion: > 0 } report
        ? report.SchemaVersion.ToString()
        : "—";

    public string LicenseText
    {
        get
        {
            if (Report is null) return "Sin información";

            var license = Report.License;
            if (license is null) return "Sin licencia registrada";

            var level = license.Level switch
            {
                "Trial" => license.TrialDaysRemaining > 0
                    ? $"Prueba · {license.TrialDaysRemaining} días"
                    : "Prueba",
                "TrialExpired" => "Prueba vencida",
                "Licensed" => "Con licencia",
                "SupportExpired" => "Licencia vencida de soporte",
                "Invalid" => "Licencia inválida",
                _ => license.Level
            };

            return string.IsNullOrWhiteSpace(license.Customer) ? level : $"{level} · {license.Customer}";
        }
    }

    public string BackupText
    {
        get
        {
            if (Report is null) return "Sin información";

            var backup = Report.LastBackup;
            if (backup is null || backup.CreatedAt == default) return "Sin respaldo registrado";

            var age = Evaluation.BackupAgeDays;
            var when = age switch
            {
                0 => "hoy",
                1 => "ayer",
                _ => $"hace {age} días"
            };

            return (backup.Verified ? "Verificado " : "Sin verificar ") + when;
        }
    }

    public string UpdatedText => Report is null
        ? "Sin información"
        : Report.GeneratedAt == default
            ? "Fecha desconocida"
            : Report.GeneratedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
}

public sealed record PanelSnapshot(
    IReadOnlyList<ProductHealth> Products,
    HealthPanelLevel Overall,
    string OverallTitle,
    string OverallDetail,
    DateTimeOffset GeneratedAt);

/// <summary>
/// Lee los health.json de la carpeta común del panel y los convierte en tarjetas.
/// Nunca lanza por un archivo ausente o inválido: eso se muestra como gris.
/// </summary>
public static class PanelLoader
{
    public static readonly string[] KnownProducts = ["posale", "centrofit", "taller", "estilo"];

    public static string DefaultDirectory =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "SistemaMaestro",
            "health");

    public static string NameFor(string product) => product switch
    {
        "posale" => "POSale",
        "centrofit" => "Centro Fit",
        "taller" => "Taller & Servicio Express",
        "estilo" => "Estilo Maestro",
        _ => product
    };

    public static PanelSnapshot Load(
        string? directory,
        DateTimeOffset now,
        HealthPanelThresholds? thresholds = null)
    {
        thresholds ??= HealthPanelThresholds.Default;
        var target = string.IsNullOrWhiteSpace(directory) ? DefaultDirectory : directory;
        var instances = ReadInstances(target);

        var products = new List<ProductHealth>();
        foreach (var product in KnownProducts)
        {
            var reportPath = instances.TryGetValue(product, out var custom) && File.Exists(custom)
                ? custom
                : Path.Combine(target, $"{product}.json");

            products.Add(ReadProduct(product, reportPath, now, thresholds));
        }

        var (level, title, detail) = Global(products);
        return new PanelSnapshot(products, level, title, detail, now);
    }

    private static ProductHealth ReadProduct(
        string product,
        string path,
        DateTimeOffset now,
        HealthPanelThresholds thresholds)
    {
        if (!File.Exists(path))
        {
            return new ProductHealth(
                product,
                NameFor(product),
                null,
                HealthPanelRules.Evaluate(null, now, thresholds),
                null);
        }

        var read = HealthCodec.ReadFile(path);
        if (!read.IsValid || read.Report is null)
        {
            var evaluation = new HealthPanelEvaluation(
                HealthPanelLevel.Gray,
                "Archivo inválido",
                $"No se pudo leer el estado de {NameFor(product)}.",
                [$"Vuelve a abrir {NameFor(product)} para regenerar su reporte."],
                null,
                true);
            return new ProductHealth(product, NameFor(product), null, evaluation, read.Error);
        }

        var report = read.Report;
        return new ProductHealth(
            product,
            NameFor(report.Product is { Length: > 0 } ? report.Product : product),
            report,
            HealthPanelRules.Evaluate(report, now, thresholds),
            null);
    }

    private static Dictionary<string, string> ReadInstances(string directory)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var path = Path.Combine(directory, "instances.json");
        if (!File.Exists(path)) return result;

        try
        {
            var document = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
            if (!document.RootElement.TryGetProperty("instances", out var list) ||
                list.ValueKind != System.Text.Json.JsonValueKind.Array)
            {
                return result;
            }

            foreach (var item in list.EnumerateArray())
            {
                if (!item.TryGetProperty("product", out var product) ||
                    !item.TryGetProperty("path", out var location)) continue;

                var name = product.GetString();
                var file = location.GetString();
                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(file)) continue;

                result[name.ToLowerInvariant()] = file;
            }
        }
        catch
        {
            // Un instances.json roto no debe impedir el panel.
        }

        return result;
    }

    private static (HealthPanelLevel Level, string Title, string Detail) Global(
        IReadOnlyList<ProductHealth> products)
    {
        if (products.Any(p => p.Evaluation.Level == HealthPanelLevel.Red))
        {
            var bad = products.First(p => p.Evaluation.Level == HealthPanelLevel.Red);
            return (HealthPanelLevel.Red, "Requiere atención", $"{bad.Name}: {bad.Evaluation.Detail}");
        }

        var amber = products.FirstOrDefault(p => p.Evaluation.Level == HealthPanelLevel.Amber);
        if (amber is not null)
        {
            return (HealthPanelLevel.Amber, "Revisa esto", $"{amber.Name}: {amber.Evaluation.Detail}");
        }

        var stale = products.FirstOrDefault(p => p.Evaluation.IsStale && p.HasReport);
        if (stale is not null)
        {
            return (HealthPanelLevel.Amber, "Información desactualizada", $"{stale.Name} no publica su estado recientemente.");
        }

        var green = products.FirstOrDefault(p => p.Evaluation.Level == HealthPanelLevel.Green);
        if (green is not null)
        {
            var missing = products.Count(p => !p.HasReport);
            var detail = missing == 0
                ? "Licencia y respaldo al día en los productos instalados."
                : $"Al día en los productos instalados; {missing} sin información.";
            return (HealthPanelLevel.Green, "Todo en orden", detail);
        }

        return (HealthPanelLevel.Gray, "Sin información",
            "Ningún producto publicó su estado en esta carpeta.");
    }
}
