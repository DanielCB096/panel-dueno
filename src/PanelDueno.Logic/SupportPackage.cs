using System.IO.Compression;
using System.Text;
using SistemaMaestro.Core.Health;

namespace PanelDueno.Logic;

public sealed record SupportPackageResult(bool Ok, string Path, string Error);

/// <summary>
/// Genera un ZIP para soporte con el estado técnico de los productos.
/// No incluye clientes, folios de licencia, rutas locales ni ventas: los
/// reportes se copian saneados y se agrega el diagnóstico ya existente.
/// </summary>
public static class SupportPackage
{
    public static SupportPackageResult Create(
        PanelSnapshot snapshot,
        string directory,
        string panelVersion,
        DateTimeOffset now)
    {
        try
        {
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, $"SistemaMaestro-soporte-{now:yyyyMMdd-HHmmss}.zip");

            using var archive = ZipFile.Open(path, ZipArchiveMode.Create);

            foreach (var product in snapshot.Products)
            {
                if (product.Report is not { } report) continue;

                var clean = Sanitize(report);
                var entry = archive.CreateEntry($"salud/{product.Product}.json", CompressionLevel.Optimal);
                using var stream = entry.Open();
                using var writer = new StreamWriter(stream, new UTF8Encoding(false));
                writer.Write(HealthCodec.Create(clean));
            }

            Write(archive, "diagnostico.txt", DiagnosticReport.Build(snapshot));
            Write(archive, "equipo.txt",
                $"Panel del dueño {panelVersion}{Environment.NewLine}" +
                $"Windows {Environment.OSVersion}{Environment.NewLine}" +
                $"Generado {now:yyyy-MM-dd HH:mm:ss zzz}{Environment.NewLine}" +
                $"Estado general {snapshot.Overall}{Environment.NewLine}" +
                $"Productos {string.Join(", ", snapshot.Products.Select(p => p.Product))}{Environment.NewLine}");

            Write(archive, "LEEME.txt",
                "Paquete de soporte de SistemaMaestro" + Environment.NewLine +
                Environment.NewLine +
                "Contenido:" + Environment.NewLine +
                "- salud/*.json: estado técnico de cada producto, saneado." + Environment.NewLine +
                "- diagnostico.txt: texto legible para soporte." + Environment.NewLine +
                "- equipo.txt: versión del panel y de Windows." + Environment.NewLine +
                Environment.NewLine +
                "No incluye clientes, ventas, socios, folios de licencia ni rutas locales." + Environment.NewLine +
                "Las rutas de respaldo se omiten; se conserva el hash, el tamaño y si fue verificado." + Environment.NewLine +
                Environment.NewLine +
                "Este paquete no sustituye un respaldo de la base de datos." + Environment.NewLine);

            return new SupportPackageResult(true, path, string.Empty);
        }
        catch (Exception exception)
        {
            return new SupportPackageResult(false, string.Empty, exception.Message);
        }
    }

    private static void Write(ZipArchive archive, string name, string content)
    {
        var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
        using var stream = entry.Open();
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.Write(content);
    }

    private static HealthReport Sanitize(HealthReport report) => new()
    {
        Version = report.Version,
        Product = report.Product,
        AppVersion = report.AppVersion,
        SchemaVersion = report.SchemaVersion,
        GeneratedAt = report.GeneratedAt,
        InstallId = string.Empty,
        License = report.License is null ? null : new LicenseSummary
        {
            HasLicense = report.License.HasLicense,
            Level = report.License.Level,
            Customer = string.Empty,
            LicenseId = string.Empty,
            SupportUntil = report.License.SupportUntil,
            TrialDaysRemaining = report.License.TrialDaysRemaining,
            ShowWarning = report.License.ShowWarning,
        },
        LastBackup = report.LastBackup is null ? null : new BackupSummary
        {
            Path = string.Empty,
            Bytes = report.LastBackup.Bytes,
            Sha256 = report.LastBackup.Sha256,
            Verified = report.LastBackup.Verified,
            CreatedAt = report.LastBackup.CreatedAt,
        },
        Warnings = [.. report.Warnings],
        Notes = report.Notes,
    };
}
