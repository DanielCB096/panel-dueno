using System.IO.Compression;
using PanelDueno.Logic;
using SistemaMaestro.Core.Health;
using Xunit;

namespace PanelDueno.Tests;

public sealed class SupportPackageTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.FromHours(-6));
    private readonly string _directory;

    public SupportPackageTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "panel-zip-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        try { Directory.Delete(_directory, true); } catch { }
    }

    [Fact]
    public void Paquete_IncluyeSaludYNoDatosSensibles()
    {
        var report = new HealthReport
        {
            Product = "taller",
            AppVersion = "0.4.1",
            SchemaVersion = 2,
            GeneratedAt = Now,
            InstallId = "equipo-123",
            License = new LicenseSummary
            {
                HasLicense = true,
                Level = "Licensed",
                Customer = "Cliente Secreto",
                LicenseId = "L-999",
            },
            LastBackup = new BackupSummary
            {
                Path = @"C:\secreto\backup.db",
                Bytes = 100,
                Sha256 = new string('a', 64),
                Verified = true,
                CreatedAt = Now.AddDays(-1),
            },
            Warnings = ["Aviso técnico"],
        };

        var product = new ProductHealth(
            "taller", "Taller", report,
            new HealthPanelEvaluation(HealthPanelLevel.Green, "Todo en orden", "", [], 1, false),
            null);
        var snapshot = new PanelSnapshot([product], HealthPanelLevel.Green, "Todo en orden", "", Now);

        var result = SupportPackage.Create(snapshot, _directory, "0.3.0", Now);

        Assert.True(result.Ok, result.Error);
        using var archive = ZipFile.OpenRead(result.Path);
        var names = archive.Entries.Select(e => e.FullName).ToList();
        Assert.Contains("salud/taller.json", names);
        Assert.Contains("diagnostico.txt", names);
        Assert.Contains("equipo.txt", names);
        Assert.Contains("LEEME.txt", names);

        var content = string.Join("\n", archive.Entries.Select(Read));
        Assert.Contains("taller", content);
        Assert.DoesNotContain("Cliente Secreto", content);
        Assert.DoesNotContain("L-999", content);
        Assert.DoesNotContain(@"C:\secreto", content);
        Assert.DoesNotContain("equipo-123", content);
    }

    [Fact]
    public void Paquete_OmiteProductosSinReporte()
    {
        var missing = new ProductHealth(
            "posale", "POSale", null,
            new HealthPanelEvaluation(HealthPanelLevel.Gray, "Sin información", "", [], null, false),
            null);
        var snapshot = new PanelSnapshot([missing], HealthPanelLevel.Gray, "Sin información", "", Now);

        var result = SupportPackage.Create(snapshot, _directory, "0.3.0", Now);

        Assert.True(result.Ok, result.Error);
        using var archive = ZipFile.OpenRead(result.Path);
        Assert.DoesNotContain("salud/posale.json", archive.Entries.Select(e => e.FullName));
        Assert.Contains("diagnostico.txt", archive.Entries.Select(e => e.FullName));
    }

    private static string Read(ZipArchiveEntry entry)
    {
        using var stream = entry.Open();
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
