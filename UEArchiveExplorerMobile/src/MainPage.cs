using System.Collections.ObjectModel;
using System.Reflection;
using CUE4Parse.FileProvider;
using CUE4Parse.Encryption.Aes;
using CUE4Parse.MappingsProvider.Usmap;
using CUE4Parse.UE4.Objects.Core.Misc;
using CUE4Parse.UE4.Versions;
using CUE4Parse.UE4.Assets.Exports.Animation;
using CUE4Parse_Conversion;
using CUE4Parse_Conversion.Options;

namespace UEArchiveExplorerMobile;

public sealed class MainPage : ContentPage
{
    private static readonly string[] SupportedExtensions =
        [".pak", ".utoc", ".ucas", ".sig", ".uasset", ".umap", ".uproject", ".usmap"];

    private readonly string _archiveDirectory =
        Path.Combine(FileSystem.AppDataDirectory, "archives");
    private readonly string _exportDirectory =
        Path.Combine(FileSystem.AppDataDirectory, "exports");

    private readonly Picker _enginePicker;
    private readonly Entry _aesKeyEntry;
    private readonly SearchBar _searchBar;
    private readonly Label _statusLabel;
    private readonly Label _countLabel;
    private readonly Label _detailLabel;
    private readonly Image _texturePreview;
    private readonly CollectionView _assetList;
    private readonly CollectionView _exportList;
    private readonly ObservableCollection<string> _assetPaths = [];
    private readonly ObservableCollection<ExportRow> _exports = [];
    private readonly Button _scanButton;
    private readonly Button _inspectButton;
    private readonly Button _exportButton;
    private readonly Button _previewButton;
    private readonly Button _shareButton;

    private DefaultFileProvider? _provider;
    private string? _selectedAssetPath;
    private ExportRow? _selectedExport;
    private string? _latestExportPath;
    private string? _latestModelPath;
    private bool _working;

    private sealed record ExportRow(string Display, string ObjectPath, string ObjectName, string ClassName);

    public MainPage()
    {
        Title = "UE Archive Explorer";
        BackgroundColor = Color.FromArgb("#101510");

        var heading = new Label
        {
            Text = "UE ARCHIVE EXPLORER",
            FontSize = 23,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#8DFF75")
        };

        var subtitle = new Label
        {
            Text = "Explorador Android para archivos de Unreal Engine 4 y 5",
            FontSize = 13,
            TextColor = Colors.LightGray
        };

        var info = new Label
        {
            Text = "Importa los archivos relacionados del mismo juego. PAK o el conjunto UTOC + UCAS. Los recursos protegidos requieren las claves y los mapas de tipos legítimos correspondientes.",
            FontSize = 13,
            TextColor = Color.FromArgb("#D4DDD2")
        };

        var pickButton = MakeButton("1. Importar archivos del juego", "#78D95F", "#0A1408");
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
                "GAME_UE5_4", "GAME_UE5_5", "GAME_UE5_6"
            },
            SelectedIndex = 0
        };

        _aesKeyEntry = new Entry
        {
            Placeholder = "Clave AES autorizada (opcional, 64 caracteres hex)",
            IsPassword = true,
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#9BA99B"),
            BackgroundColor = Color.FromArgb("#202820")
        };

        _scanButton = MakeButton("2. Montar archivos y buscar recursos", "#293B2A");
        _scanButton.Clicked += async (_, _) => await ScanArchivesAsync();

        _statusLabel = new Label
        {
            Text = "Estado: importa los archivos del juego para comenzar.",
            FontSize = 12,
            TextColor = Colors.LightGray
        };

        _countLabel = new Label
        {
            Text = "Paquetes: 0",
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.White
        };

        _searchBar = new SearchBar
        {
            Placeholder = "Buscar Ben, Kevin, Gwen, Mesh, Texture...",
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#9BA99B"),
            BackgroundColor = Color.FromArgb("#202820")
        };
        _searchBar.TextChanged += (_, _) => ApplyAssetFilter();

        _assetList = new CollectionView
        {
            ItemsSource = _assetPaths,
            SelectionMode = SelectionMode.Single,
            HeightRequest = 235,
            EmptyView = new Label { Text = "Todavía no hay paquetes. Monta primero los archivos.", TextColor = Colors.LightGray }
        };
        _assetList.SelectionChanged += async (_, e) =>
        {
            if (e.CurrentSelection.FirstOrDefault() is string path)
                await OpenPackageAsync(path);
        };

        _exportList = new CollectionView
        {
            ItemsSource = _exports,
            SelectionMode = SelectionMode.Single,
            HeightRequest = 210,
            ItemTemplate = new DataTemplate(() =>
            {
                var label = new Label
                {
                    FontSize = 12,
                    TextColor = Color.FromArgb("#E0E8DF"),
                    Margin = new Thickness(8, 7)
                };
                label.SetBinding(Label.TextProperty, nameof(ExportRow.Display));
                return new Border
                {
                    Stroke = Color.FromArgb("#344234"),
                    StrokeThickness = 1,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 },
                    Padding = 2,
                    Margin = new Thickness(0, 3),
                    Content = label
                };
            })
        };
        _exportList.SelectionChanged += (_, e) =>
        {
            _selectedExport = e.CurrentSelection.FirstOrDefault() as ExportRow;
            _inspectButton.IsEnabled = _selectedExport is not null;
            _exportButton.IsEnabled = _selectedExport is not null;
        };

        _inspectButton = MakeButton("3. Ver detalles del objeto", "#304634");
        _inspectButton.IsEnabled = false;
        _inspectButton.Clicked += async (_, _) => await InspectSelectedAsync();

        _exportButton = MakeButton("4. Exportar objeto seleccionado", "#3A4E38");
        _exportButton.IsEnabled = false;
        _exportButton.Clicked += async (_, _) => await ExportSelectedAsync();

        _previewButton = MakeButton("Abrir visor 3D del último modelo", "#25475C");
        _previewButton.IsEnabled = false;
        _previewButton.Clicked += async (_, _) => await PreviewLatestModelAsync();

        _shareButton = MakeButton("Compartir último archivo exportado", "#25475C");
        _shareButton.IsEnabled = false;
        _shareButton.Clicked += async (_, _) => await ShareLatestExportAsync();

        _detailLabel = new Label
        {
            Text = "Detalles del objeto seleccionado aparecerán aquí.",
            FontSize = 12,
            TextColor = Color.FromArgb("#D4DDD2")
        };

        _texturePreview = new Image
        {
            HeightRequest = 210,
            Aspect = Aspect.AspectFit,
            BackgroundColor = Color.FromArgb("#171F17")
        };

        var footer = new Label
        {
            Text = "Nota: el visor 3D inicial muestra geometría estática GLB. Texturas, esqueletos y reproducción de animaciones se están ampliando por etapas. La compatibilidad depende de la versión del juego, mapas .usmap y códecs usados.",
            FontSize = 11,
            TextColor = Color.FromArgb("#AEB9AE")
        };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16, 22),
                Spacing = 11,
                Children =
                {
                    heading, subtitle, info, pickButton,
                    new Label { Text = "Versión del motor", TextColor = Colors.White, FontAttributes = FontAttributes.Bold },
                    _enginePicker, _aesKeyEntry, _scanButton,
                    _statusLabel, _countLabel, _searchBar, _assetList,
                    new Label { Text = "Objetos dentro del paquete", TextColor = Color.FromArgb("#8DFF75"), FontAttributes = FontAttributes.Bold, FontSize = 16 },
                    _exportList, _inspectButton, _detailLabel, _exportButton,
                    _texturePreview, _previewButton, _shareButton, footer
                }
            }
        };
    }

    private static Button MakeButton(string text, string background, string foreground = "#FFFFFF") => new()
    {
        Text = text,
        BackgroundColor = Color.FromArgb(background),
        TextColor = Color.FromArgb(foreground),
        CornerRadius = 12,
        HeightRequest = 49
    };

    private async Task PickFilesAsync()
    {
        if (_working) return;

        try
        {
            var files = await FilePicker.Default.PickMultipleAsync(new PickOptions
            {
                PickerTitle = "Selecciona PAK / UTOC / UCAS y archivos relacionados"
            });

            if (files is null) return;

            Directory.CreateDirectory(_archiveDirectory);
            var copied = 0;
            var ignored = 0;

            foreach (var file in files)
            {
                var safeName = Path.GetFileName(file.FileName);
                var extension = Path.GetExtension(safeName);
                if (!SupportedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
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

            _provider = null;
            _assetPaths.Clear();
            _exports.Clear();
            _statusLabel.Text = $"Importados: {copied}. Ignorados: {ignored}.";
            _countLabel.Text = "Paquetes: 0";
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"No se pudieron importar los archivos: {ex.Message}";
        }
    }

    private async Task ScanArchivesAsync()
    {
        if (_working) return;
        if (!Directory.Exists(_archiveDirectory) || !Directory.EnumerateFiles(_archiveDirectory).Any())
        {
            _statusLabel.Text = "Primero importa los archivos del juego.";
            return;
        }

        _working = true;
        _scanButton.IsEnabled = false;
        _statusLabel.Text = "Montando archivos Unreal y leyendo el índice…";
        _assetPaths.Clear();
        _exports.Clear();
        _provider = null;

        try
        {
            var engineName = _enginePicker.SelectedItem?.ToString() ?? "GAME_UE4_27";
            var aesKey = _aesKeyEntry.Text?.Trim();
            if (!string.IsNullOrWhiteSpace(aesKey))
            {
                var keyHex = aesKey.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? aesKey[2..] : aesKey;
                if (keyHex.Length != 64 || !keyHex.All(Uri.IsHexDigit))
                    throw new InvalidOperationException("La clave AES debe tener 64 caracteres hexadecimales (256 bits).");
                aesKey = "0x" + keyHex;
            }

            var result = await Task.Run(() =>
            {
                if (!Enum.TryParse<EGame>(engineName, out var game))
                    throw new InvalidOperationException($"Versión Unreal no reconocida: {engineName}");

                var provider = new DefaultFileProvider(
                    _archiveDirectory,
                    SearchOption.TopDirectoryOnly,
                    new VersionContainer(game),
                    StringComparer.OrdinalIgnoreCase);

                var mappingFile = Directory.EnumerateFiles(_archiveDirectory, "*.usmap").FirstOrDefault();
                if (mappingFile is not null)
                    provider.MappingsContainer = new FileUsmapTypeMappingsProvider(mappingFile);

                provider.Initialize();

                var submittedKeys = 0;
                if (!string.IsNullOrWhiteSpace(aesKey))
                {
                    submittedKeys = provider.SubmitKey(new FGuid(), new FAesKey(aesKey));
                    provider.PostMount();
                }
                var paths = provider.Files.Values
                    .Where(x => x.Path.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase)
                             || x.Path.EndsWith(".umap", StringComparison.OrdinalIgnoreCase))
                    .Select(x => x.Path)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                return (provider, paths, submittedKeys, hasMapping: mappingFile is not null);
            });

            _provider = result.provider;
            foreach (var path in result.paths)
                _assetPaths.Add(path);

            _countLabel.Text = $"Paquetes detectados: {_assetPaths.Count:N0}";
            var extra = result.hasMapping
                ? " Mapa .usmap cargado."
                : " Sin .usmap.";
            if (result.submittedKeys > 0) extra += $" Claves aceptadas: {result.submittedKeys}.";
            else if (!string.IsNullOrWhiteSpace(aesKey)) extra += " La clave no desbloqueó ningún contenedor.";
            _statusLabel.Text = _assetPaths.Count == 0
                ? "No se detectaron paquetes .uasset/.umap. Revisa la versión y los archivos seleccionados."
                : "Índice leído. Usa el buscador para filtrar los paquetes." + extra;
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"No se pudo leer el índice: {ex.Message}";
        }
        finally
        {
            _working = false;
            _scanButton.IsEnabled = true;
        }
    }

    private void ApplyAssetFilter()
    {
        if (_provider is null) return;
        var query = _searchBar.Text?.Trim();
        var source = string.IsNullOrWhiteSpace(query)
            ? _provider.Files.Values
                .Where(x => x.Path.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase)
                         || x.Path.EndsWith(".umap", StringComparison.OrdinalIgnoreCase))
                .Select(x => x.Path)
            : _provider.Files.Values
                .Where(x => (x.Path.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase)
                          || x.Path.EndsWith(".umap", StringComparison.OrdinalIgnoreCase))
                         && x.Path.Contains(query, StringComparison.OrdinalIgnoreCase))
                .Select(x => x.Path);

        var filtered = source.Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .Take(1500)
            .ToList();

        _assetPaths.Clear();
        foreach (var path in filtered) _assetPaths.Add(path);
        _countLabel.Text = $"Resultados de búsqueda: {filtered.Count:N0}" +
            (filtered.Count == 1500 ? " (límite visual 1,500)" : "");
    }

    private async Task OpenPackageAsync(string path)
    {
        if (_working || _provider is null) return;
        _working = true;
        _selectedAssetPath = path;
        _exports.Clear();
        _selectedExport = null;
        _inspectButton.IsEnabled = false;
        _exportButton.IsEnabled = false;
        _detailLabel.Text = "Abriendo paquete y leyendo objetos…";
        _statusLabel.Text = $"Paquete: {Path.GetFileName(path)}";

        try
        {
            var rows = await Task.Run(() =>
            {
                var package = _provider.LoadPackage(path);
                return package.GetExports()
                    .Select(obj =>
                    {
                        var objectName = obj.Name.ToString();
                        var className = obj.GetType().Name;
                        var objectPath = path + "." + objectName;
                        return new ExportRow($"{className}  •  {objectName}", objectPath, objectName, className);
                    })
                    .OrderBy(x => x.ClassName, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(x => x.ObjectName, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            });

            foreach (var row in rows) _exports.Add(row);
            _statusLabel.Text = $"Objetos encontrados en el paquete: {rows.Count}.";
            _detailLabel.Text = rows.Count == 0
                ? "El paquete no contiene exports legibles."
                : "Selecciona un objeto y pulsa «Ver detalles» o «Exportar».";
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"Error al abrir el paquete: {ex.Message}";
            _detailLabel.Text = "Este paquete puede necesitar otra versión del motor o un mapa .usmap.";
        }
        finally
        {
            _working = false;
        }
    }

    private async Task InspectSelectedAsync()
    {
        if (_working || _provider is null || _selectedExport is null) return;
        _working = true;
        _inspectButton.IsEnabled = false;
        _statusLabel.Text = "Leyendo metadatos del objeto…";

        try
        {
            var details = await Task.Run(() =>
            {
                var obj = _provider.LoadPackageObject(_selectedExport.ObjectPath);
                return BuildObjectDetails(obj);
            });

            _detailLabel.Text = details;
            _statusLabel.Text = "Metadatos cargados.";
        }
        catch (Exception ex)
        {
            _detailLabel.Text = $"No se pudieron leer los detalles: {ex.Message}";
            _statusLabel.Text = "La lectura del objeto no se completó.";
        }
        finally
        {
            _working = false;
            _inspectButton.IsEnabled = _selectedExport is not null;
        }
    }

    private static string BuildObjectDetails(object obj)
    {
        var lines = new List<string>
        {
            $"Nombre: {ReadProperty(obj, "Name") ?? "(sin nombre)"}",
            $"Clase C#: {obj.GetType().FullName}",
            "Propiedades públicas:"
        };

        foreach (var property in obj.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
                     .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
                     .Take(35))
        {
            if (property.Name is "Outer" or "Class" or "Package" or "Properties") continue;
            try
            {
                var value = property.GetValue(obj);
                if (value is null) continue;

                string display = value switch
                {
                    string or bool or byte or short or int or long or float or double or decimal or Enum
                        => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "",
                    System.Collections.ICollection collection => $"{value.GetType().Name} ({collection.Count} elementos)",
                    _ => value.GetType().Name
                };

                if (display.Length > 180) display = display[..180] + "…";
                lines.Add($"• {property.Name}: {display}");
            }
            catch
            {
                // Some parsed properties require unavailable bulk data; skip them safely.
            }
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string? ReadProperty(object obj, string name)
    {
        try { return Convert.ToString(obj.GetType().GetProperty(name)?.GetValue(obj)); }
        catch { return null; }
    }

    private async Task ExportSelectedAsync()
    {
        if (_working || _provider is null || _selectedExport is null) return;
        _working = true;
        _exportButton.IsEnabled = false;
        _statusLabel.Text = "Preparando exportación…";
        _texturePreview.Source = null;
        _latestExportPath = null;
        _latestModelPath = null;
        _previewButton.IsEnabled = false;
        _shareButton.IsEnabled = false;

        try
        {
            var exportRow = _selectedExport;
            var result = await Task.Run(async () =>
            {
                var exportObject = _provider.LoadPackageObject(exportRow.ObjectPath);
                var className = exportObject.GetType().Name;
                var isAnimation = exportObject is UAnimationAsset
                    || className.Contains("AnimSequence", StringComparison.OrdinalIgnoreCase)
                    || className.Contains("AnimMontage", StringComparison.OrdinalIgnoreCase);
                var isTexture = className.Contains("Texture", StringComparison.OrdinalIgnoreCase);
                var isMesh = className.Contains("StaticMesh", StringComparison.OrdinalIgnoreCase)
                    || className.Contains("SkeletalMesh", StringComparison.OrdinalIgnoreCase)
                    || className.Contains("SkinnedAsset", StringComparison.OrdinalIgnoreCase);

                if (!isAnimation && !isTexture && !isMesh
                    && !className.Contains("Material", StringComparison.OrdinalIgnoreCase))
                    throw new NotSupportedException($"La exportación directa de {className} aún no está habilitada.");

                Directory.CreateDirectory(_exportDirectory);
                var session = new ExportSession { MaxDegreeOfParallelism = 1 };
                session.Add(exportObject);

                var format = isAnimation ? EMeshFormat.UEFormat : EMeshFormat.Gltf2;
                var options = new ExportOptions(
                    meshFormat: format,
                    texturePlatform: CUE4Parse.UE4.Assets.Exports.Texture.ETexturePlatform.DesktopMobile,
                    textureFormat: ETextureFormat.Png,
                    exportMaterials: true,
                    exportMorphTargets: true);

                var results = await session.RunAsync(_exportDirectory, options);
                var files = results.Where(r => r.Success)
                    .SelectMany(r => r.DiskFilePaths ?? Array.Empty<string>())
                    .Where(File.Exists)
                    .ToList();

                if (files.Count == 0)
                {
                    var errors = string.Join("; ", results.Where(r => r.Error is not null).Select(r => r.Error!.Message));
                    throw new IOException("El exportador no produjo archivos. " + errors);
                }

                return files;
            });

            _latestExportPath = result.FirstOrDefault();
            _latestModelPath = result.FirstOrDefault(x => x.EndsWith(".glb", StringComparison.OrdinalIgnoreCase));

            var png = result.FirstOrDefault(x => x.EndsWith(".png", StringComparison.OrdinalIgnoreCase));
            if (png is not null)
            {
                _texturePreview.Source = ImageSource.FromFile(png);
                _texturePreview.HeightRequest = 260;
            }

            _shareButton.IsEnabled = !string.IsNullOrWhiteSpace(_latestExportPath);
            _previewButton.IsEnabled = !string.IsNullOrWhiteSpace(_latestModelPath);
            _statusLabel.Text = $"Exportación completada: {result.Count} archivo(s). Guardados dentro de la carpeta privada de la app.";
            _detailLabel.Text = string.Join(Environment.NewLine, result.Select(x => $"{Path.GetFileName(x)}  •  {new FileInfo(x).Length / 1024:N0} KB"));
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"No se pudo exportar: {ex.Message}";
        }
        finally
        {
            _working = false;
            _exportButton.IsEnabled = _selectedExport is not null;
        }
    }

    private async Task PreviewLatestModelAsync()
    {
        if (string.IsNullOrWhiteSpace(_latestModelPath) || !File.Exists(_latestModelPath)) return;
        try
        {
            await Navigation.PushAsync(new GlbPreviewPage(_latestModelPath));
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"No se pudo abrir el visor: {ex.Message}";
        }
    }

    private async Task ShareLatestExportAsync()
    {
        if (string.IsNullOrWhiteSpace(_latestExportPath) || !File.Exists(_latestExportPath)) return;
        try
        {
            await Share.Default.RequestAsync(new ShareFileRequest(
                "Exportación de UE Archive Explorer",
                new ShareFile(_latestExportPath)));
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"No se pudo compartir el archivo: {ex.Message}";
        }
    }
}
