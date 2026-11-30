using PanelDueno.Logic;
using SistemaMaestro.Core.Health;
using Xunit;

namespace PanelDueno.Tests;

public sealed class PanelLoaderTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.FromHours(-6));
    private readonly string _directory;

    public PanelLoaderTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "panel-dueno-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        try { Directory.Delete(_directory, true); } catch { }
    }

    [Fact]
    public void CarpetaVacia_TodosGris()
    {
        var snapshot = PanelLoader.Load(_directory, Now);

        Assert.Equal(4, snapshot.Products.Count);
        Assert.All(snapshot.Products, p => Assert.Equal(HealthPanelLevel.Gray, p.Evaluation.Level));
        Assert.Equal(HealthPanelLevel.Gray, snapshot.Overall);
    }

    [Fact]
    public void ReporteSano_EsVerdeYSeNombra()
    {
        Write("taller", Report("taller", backup: Now.AddDays(-1)));

        var snapshot = PanelLoader.Load(_directory, Now);
        var taller = snapshot.Products.Single(p => p.Product == "taller");

        Assert.Equal("Taller & Servicio Express", taller.Name);
        Assert.Equal(HealthPanelLevel.Green, taller.Evaluation.Level);
        Assert.Equal("0.4.1", taller.Version);
        Assert.Equal(HealthPanelLevel.Green, snapshot.Overall);
    }

    [Fact]
    public void EstiloSeMuestraConSuNombre()
    {
        Write("estilo", Report("estilo", backup: Now.AddDays(-1)));

        var snapshot = PanelLoader.Load(_directory, Now);
        var estilo = snapshot.Products.Single(p => p.Product == "estilo");

        Assert.Equal("Estilo Maestro", estilo.Name);
        Assert.Equal(HealthPanelLevel.Green, estilo.Evaluation.Level);
    }

    [Fact]
    public void ArchivoInvalido_EsGrisConError()
    {
        File.WriteAllText(Path.Combine(_directory, "posale.json"), "{ roto");

        var snapshot = PanelLoader.Load(_directory, Now);
        var posale = snapshot.Products.Single(p => p.Product == "posale");

        Assert.Equal(HealthPanelLevel.Gray, posale.Evaluation.Level);
        Assert.False(string.IsNullOrWhiteSpace(posale.Error));
        Assert.False(posale.HasReport);
    }

    [Fact]
    public void ReporteViejo_EsGrisYElGlobalPideAtencion()
    {
        Write("centrofit", Report("centrofit", backup: Now.AddDays(-1), generatedAt: Now.AddHours(-30)));

        var snapshot = PanelLoader.Load(_directory, Now);
        var centro = snapshot.Products.Single(p => p.Product == "centrofit");

        Assert.True(centro.Evaluation.IsStale);
        Assert.Equal(HealthPanelLevel.Amber, snapshot.Overall);
    }

    [Fact]
    public void LicenciaInvalida_GlobalRojo()
    {
        Write("posale", Report("posale", level: "Invalid", backup: Now.AddDays(-1)));

        var snapshot = PanelLoader.Load(_directory, Now);

        Assert.Equal(HealthPanelLevel.Red, snapshot.Overall);
        Assert.Contains("POSale", snapshot.OverallDetail);
    }

    [Fact]
    public void FaltanteYVerde_GlobalVerde()
    {
        Write("taller", Report("taller", backup: Now.AddDays(-1)));

        var snapshot = PanelLoader.Load(_directory, Now);

        Assert.Equal(HealthPanelLevel.Green, snapshot.Overall);
        Assert.Contains("sin información", snapshot.OverallDetail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void InstancesJson_ApuntaAOtraRuta()
    {
        var other = Path.Combine(_directory, "otra");
        Directory.CreateDirectory(other);
        var path = Path.Combine(other, "reporte.json");
        File.WriteAllText(path, HealthCodec.Create(Report("taller", backup: Now.AddDays(-1))));
        File.WriteAllText(
            Path.Combine(_directory, "instances.json"),
            $$"""{"instances":[{"product":"taller","path":"{{path.Replace("\\", "\\\\")}}"}]}""");

        var snapshot = PanelLoader.Load(_directory, Now);
        var taller = snapshot.Products.Single(p => p.Product == "taller");

        Assert.True(taller.HasReport);
        Assert.Equal(HealthPanelLevel.Green, taller.Evaluation.Level);
    }

    [Fact]
    public void Diagnostico_NoIncluyeClienteNiRutas()
    {
        Write("posale", Report("posale", backup: Now.AddDays(-1), customer: "Cliente Secreto"));

        var snapshot = PanelLoader.Load(_directory, Now);
        var text = DiagnosticReport.Build(snapshot);

        Assert.Contains("Panel del dueño", text);
        Assert.Contains("POSale", text);
        Assert.DoesNotContain("Cliente Secreto", text);
        Assert.DoesNotContain(_directory, text);
    }

    private void Write(string product, HealthReport report) =>
        File.WriteAllText(Path.Combine(_directory, $"{product}.json"), HealthCodec.Create(report));

    private static HealthReport Report(
        string product,
        string level = "Licensed",
        DateTimeOffset? backup = null,
        DateTimeOffset? generatedAt = null,
        string customer = "",
        bool verified = true) => new()
    {
        Product = product,
        AppVersion = "0.4.1",
        SchemaVersion = 3,
        GeneratedAt = generatedAt ?? Now,
        License = new LicenseSummary
        {
            HasLicense = level == "Licensed",
            Level = level,
            Customer = customer,
            LicenseId = "L-123",
            ShowWarning = false
        },
        LastBackup = backup is null ? null : new BackupSummary
        {
            Path = "backup.db",
            Bytes = 100,
            Sha256 = new string('a', 64),
            Verified = verified,
            CreatedAt = backup.Value
        },
        Warnings = []
    };
}
