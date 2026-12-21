using System.Collections.ObjectModel;
using CUE4Parse.FileProvider;
using CUE4Parse.UE4.Versions;

namespace UEArchiveExplorerMobile;

public sealed class MainPage : ContentPage
{
    private static readonly string[] SupportedExtensions =
        [".pak", ".utoc", ".ucas", ".sig", ".uasset", ".umap", ".uproject"];

    private readonly string _archiveDirectory =
        Path.Combine(FileSystem.AppDataDirectory, "archives");
    private readonly Picker _enginePicker;
    private readonly Label _statusLabel;
    private readonly Label _countLabel;
    private readonly ObservableCollection<string> _packageNames = [];
    private readonly Button _scanButton;
    private bool _working;

    public MainPage()
    {
        Title = "UE Archive Explorer";
        BackgroundColor = Color.FromArgb("#101510");

        var heading = new Label
        {
            Text = "UE ARCHIVE EXPLORER",
            FontSize = 22,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#8DFF75")
        };

        var subtitle = new Label
        {
            Text = "Lector móvil experimental basado en CUE4Parse",
            FontSize = 13,
            TextColor = Colors.LightGray
        };

        var info = new Label
        {
            Text = "Selecciona juntos los archivos relacionados del juego: .pak o el conjunto .utoc + .ucas. Incluye .sig si existe.",
            FontSize = 13,
            TextColor = Color.FromArgb("#D4DDD2")
        };

        var pickButton = new Button
        {
            Text = "1. Seleccionar archivos del juego",
            BackgroundColor = Color.FromArgb("#78D95F"),
            TextColor = Color.FromArgb("#0A1408"),
            CornerRadius = 12,
            HeightRequest = 52
        };
        pickButton.Clicked += async (_, _) => await PickFilesAsync();

        _enginePicker = new Picker
        {
            Title = "Versión de Unreal Engine",
            TextColor = Colors.White,
            BackgroundColor = Color.FromArgb("#202820"),
            ItemsSource = new List<string>
            {
                "GAME_UE4_27",
                "GAME_UE5_0", "GAME_UE5_1", "GAME_UE5_2", "GAME_UE5_3",
                "GAME_UE5_4", "GAME_UE5_5", "GAME_UE5_6", "GAME_UE5_7",
                "GAME_UE5_8", "GAME_UE5_9"
            },
            SelectedIndex = 0
        };

        var versionNote = new Label
        {
            Text = "La versión exacta del juego debe confirmarse. Una versión incorrecta puede impedir la lectura.",
            FontSize = 12,
            TextColor = Color.FromArgb("#D3C58B")
        };

        _scanButton = new Button
        {
            Text = "2. Leer índice y listar recursos",
            BackgroundColor = Color.FromArgb("#293B2A"),
            TextColor = Colors.White,
            CornerRadius = 12,
            HeightRequest = 50
        };
        _scanButton.Clicked += async (_, _) => await ScanArchivesAsync();

        _statusLabel = new Label
        {
            Text = "Estado: todavía no se han seleccionado archivos.",
            FontSize = 12,
            TextColor = Colors.LightGray
        };

        _countLabel = new Label
        {
            Text = "Recursos encontrados: 0",
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.White
        };

        var packageList = new CollectionView
        {
            ItemsSource = _packageNames,
            SelectionMode = SelectionMode.None,
            HeightRequest = 350,
            ItemTemplate = new DataTemplate(() =>
            {
                var label = new Label
                {
                    FontSize = 12,
                    TextColor = Color.FromArgb("#E0E8DF"),
                    Margin = new Thickness(8, 7)
                };
                label.SetBinding(Label.TextProperty, ".");
                return new Border
                {
                    Stroke = Color.FromArgb("#344234"),
                    StrokeThickness = 1,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle
                        { CornerRadius = 8 },
                    Padding = 2,
                    Margin = new Thickness(0, 3),
                    Content = label
                };
            })
        };

        var footer = new Label
        {
            Text = "Prototipo inicial. Aún no incluye visor 3D ni exportación. Los archivos se copian al almacenamiento privado de la app: revisa el espacio libre.",
            FontSize = 11,
            TextColor = Color.FromArgb("#AEB9AE")
        };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16, 24),
                Spacing = 12,
                Children =
                {
                    heading, subtitle, info, pickButton,
                    new Label
                    {
                        Text = "Versión del motor",
                        TextColor = Colors.White,
                        FontAttributes = FontAttributes.Bold
                    },
                    _enginePicker, versionNote, _scanButton,
                    _statusLabel, _countLabel, packageList, footer
                }
            }
        };
    }

    private async Task PickFilesAsync()
    {
        if (_working) return;

        try
        {
            var files = await FilePicker.Default.PickMultipleAsync(new PickOptions
            {
                PickerTitle = "Selecciona los archivos PAK / UTOC / UCAS del juego"
            });

            if (files is null) return;

            Directory.CreateDirectory(_archiveDirectory);
            var copied = 0;
            var ignored = 0;

            foreach (var file in files)
            {
                var safeName = Path.GetFileName(file.FileName);
                var extension = Path.GetExtension(safeName);
                if (!SupportedExtensions.Contains(
                    extension, StringComparer.OrdinalIgnoreCase))
                {
                    ignored++;
                    continue;
                }

                var destination = Path.Combine(_archiveDirectory, safeName);
                await using var sourceStream = await file.OpenReadAsync();
                await using var targetStream = new FileStream(
                    destination, FileMode.Create, FileAccess.Write, FileShare.None,
                    bufferSize: 1024 * 1024, useAsync: true);
                await sourceStream.CopyToAsync(targetStream);
                copied++;
            }

            _statusLabel.Text =
                $"Archivos copiados: {copied}. Omitidos por extensión: {ignored}.";
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"No se pudieron importar los archivos: {ex.Message}";
        }
    }

    private async Task ScanArchivesAsync()
    {
        if (_working) return;
        if (!Directory.Exists(_archiveDirectory)
            || !Directory.EnumerateFiles(_archiveDirectory).Any())
        {
            _statusLabel.Text = "Primero selecciona los archivos del juego.";
            return;
        }

        _working = true;
        _scanButton.IsEnabled = false;
        _statusLabel.Text = "Leyendo archivos Unreal…";
        _packageNames.Clear();

        try
        {
            var engineName = _enginePicker.SelectedItem?.ToString()
                ?? "GAME_UE4_27";

            var entries = await Task.Run(() =>
            {
                if (!Enum.TryParse<EGame>(engineName, out var game))
                    throw new InvalidOperationException(
                        $"Versión de Unreal no reconocida: {engineName}");

                var provider = new DefaultFileProvider(
                    _archiveDirectory,
                    SearchOption.TopDirectoryOnly,
                    new VersionContainer(game),
                    StringComparer.OrdinalIgnoreCase);

                provider.Initialize();
                return provider.Files.Keys
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            });

            foreach (var entry in entries)
                _packageNames.Add(entry);

            _countLabel.Text = $"Recursos encontrados: {entries.Count}";
            _statusLabel.Text = entries.Count == 0
                ? "No aparecieron recursos. Comprueba la versión y que estén todos los archivos."
                : "Índice leído. Desplázate por la lista para revisar las rutas.";
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"Error al leer los archivos: {ex.Message}";
        }
        finally
        {
            _working = false;
            _scanButton.IsEnabled = true;
        }
    }
}
