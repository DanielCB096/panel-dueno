using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using PanelDueno.Logic;
using SistemaMaestro.Core.Health;

namespace PanelDueno;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _timer;
    private string _directory;
    private PanelSnapshot? _snapshot;

    public MainWindow()
    {
        InitializeComponent();

        var argument = Environment.GetCommandLineArgs()
            .Skip(1)
            .FirstOrDefault(a => !a.StartsWith('-'));
        _directory = string.IsNullOrWhiteSpace(argument)
            ? PanelSettings.Load()
            : argument;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(60) };
        _timer.Tick += (_, _) => Refresh();
        Loaded += (_, _) =>
        {
            Refresh();
            _timer.Start();
        };
        Activated += (_, _) => Refresh();
    }

    private void Refresh()
    {
        try
        {
            _snapshot = PanelLoader.Load(_directory, DateTimeOffset.Now);
            Cards.ItemsSource = _snapshot.Products.Select(CardViewModel.From).ToList();
            ApplyBanner(_snapshot);
            DirectoryText.Text = _directory;
            UpdatedText.Text = $"Última lectura: {DateTime.Now:HH:mm:ss}";
        }
        catch (Exception exception)
        {
            GlobalBanner.Background = Palette.Solid("#FDE7E7");
            GlobalDot.Background = Palette.Solid("#A61B1B");
            GlobalTitle.Text = "No se pudo leer el panel";
            GlobalTitle.Foreground = Palette.Solid("#A61B1B");
            GlobalDetail.Text = "Revisa la carpeta configurada o vuelve a intentarlo.";
            UpdatedText.Text = exception.Message;
        }
    }

    private void ApplyBanner(PanelSnapshot snapshot)
    {
        var (foreground, background) = Palette.For(snapshot.Overall);
        GlobalBanner.Background = Palette.Solid(background);
        GlobalDot.Background = Palette.Solid(foreground);
        GlobalTitle.Foreground = Palette.Solid(foreground);
        GlobalTitle.Text = snapshot.OverallTitle;
        GlobalDetail.Text = snapshot.OverallDetail;
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => Refresh();

    private void Choose_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "Carpeta de reportes de salud",
            InitialDirectory = Directory.Exists(_directory) ? _directory : PanelLoader.DefaultDirectory
        };

        if (dialog.ShowDialog(this) == true)
        {
            _directory = dialog.FolderName;
            PanelSettings.Save(_directory);
            Refresh();
        }
    }

    private void Package_Click(object sender, RoutedEventArgs e)
    {
        if (_snapshot is null) return;

        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        var directory = Path.Combine(
            string.IsNullOrWhiteSpace(desktop) ? Path.GetTempPath() : desktop,
            "SistemaMaestro-soporte");
        var version = typeof(MainWindow).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

        var result = SupportPackage.Create(_snapshot, directory, version, DateTimeOffset.Now);
        if (!result.Ok)
        {
            MessageBox.Show(this, "No se pudo crear el paquete: " + result.Error,
                "Paquete de soporte", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{result.Path}\"")
            {
                UseShellExecute = true,
            });
        }
        catch
        {
            // Si no se abre el explorador, la ruta se muestra igual.
        }

        MessageBox.Show(this,
            "Paquete creado:\n" + result.Path +
            "\n\nNo incluye clientes, ventas, folios ni rutas locales.",
            "Paquete de soporte", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        if (_snapshot is null) return;

        try
        {
            Clipboard.SetText(DiagnosticReport.Build(_snapshot));
            UpdatedText.Text = "Diagnóstico copiado al portapapeles.";
        }
        catch
        {
            UpdatedText.Text = "No se pudo copiar; cierra otras apps que usen el portapapeles.";
        }
    }

}

public sealed class CardViewModel
{
    public required string Name { get; init; }
    public required string VersionText { get; init; }
    public required string LicenseText { get; init; }
    public required string BackupText { get; init; }
    public required string UpdatedText { get; init; }
    public required string LevelTitle { get; init; }
    public required string LevelDetail { get; init; }
    public required Brush LevelBrush { get; init; }
    public required Brush BadgeBackground { get; init; }
    public required IReadOnlyList<string> Actions { get; init; }
    public required IReadOnlyList<string> Warnings { get; init; }
    public Visibility ActionsVisibility => Actions.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    public Visibility WarningsVisibility => Warnings.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

    public static CardViewModel From(ProductHealth product)
    {
        var (foreground, background) = Palette.For(product.Evaluation.Level);
        return new CardViewModel
        {
            Name = product.Name,
            VersionText = $"Versión {product.Version} · Esquema {product.Schema}",
            LicenseText = product.LicenseText,
            BackupText = product.BackupText,
            UpdatedText = product.UpdatedText,
            LevelTitle = product.Evaluation.Title,
            LevelDetail = product.Evaluation.Detail,
            LevelBrush = Palette.Solid(foreground),
            BadgeBackground = Palette.Solid(background),
            Actions = product.Evaluation.Actions,
            Warnings = product.Report?.Warnings ?? []
        };
    }
}

internal static class Palette
{
    public static (string Foreground, string Background) For(HealthPanelLevel level) => level switch
    {
        HealthPanelLevel.Green => ("#1B7F3B", "#E6F4EA"),
        HealthPanelLevel.Amber => ("#8A5A00", "#FFF4D6"),
        HealthPanelLevel.Red => ("#A61B1B", "#FDE7E7"),
        _ => ("#5F6368", "#EDEEF2")
    };

    public static Brush Solid(string hex) =>
        new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
}

internal static class PanelSettings
{
    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PanelDueno",
        "config.json");

    public static string Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return PanelLoader.DefaultDirectory;
            using var document = JsonDocument.Parse(File.ReadAllText(FilePath));
            var directory = document.RootElement.TryGetProperty("directory", out var value)
                ? value.GetString()
                : null;
            return string.IsNullOrWhiteSpace(directory) ? PanelLoader.DefaultDirectory : directory;
        }
        catch
        {
            return PanelLoader.DefaultDirectory;
        }
    }

    public static void Save(string directory)
    {
        try
        {
            var folder = Path.GetDirectoryName(FilePath)!;
            Directory.CreateDirectory(folder);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(new { directory }));
        }
        catch
        {
            // Recordar la carpeta es opcional; no debe romper el panel.
        }
    }
}
