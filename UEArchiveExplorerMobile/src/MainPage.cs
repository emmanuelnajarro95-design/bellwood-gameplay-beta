using System.Collections.ObjectModel;
using System.IO.Compression;
using System.Reflection;
using CUE4Parse.FileProvider;
using CUE4Parse.Encryption.Aes;
using CUE4Parse.MappingsProvider.Usmap;
using CUE4Parse.UE4.Objects.Core.Misc;
using CUE4Parse.UE4.Versions;
using CUE4Parse.UE4.IO;
using CUE4Parse.UE4.Assets.Exports.Animation;
using CUE4Parse_Conversion;
using CUE4Parse_Conversion.Options;

namespace UEArchiveExplorerMobile;

public sealed class MainPage : ContentPage
{
    private static readonly string[] SupportedExtensions =
    [
        ".pak", ".utoc", ".ucas", ".sig", ".uasset", ".umap", ".uexp",
        ".ubulk", ".uptnl", ".tfc", ".uproject", ".uplugin", ".usmap",
        ".ini", ".locres", ".locmeta", ".bin", ".zip"
    ];

    private readonly string _archiveDirectory = Path.Combine(FileSystem.AppDataDirectory, "archives");
    private readonly string _exportDirectory = Path.Combine(FileSystem.AppDataDirectory, "exports");
    private readonly Picker _enginePicker;
    private readonly Entry _aesKeyEntry;
    private readonly Entry _aesGuidEntry;
    private readonly SearchBar _searchBar;
    private readonly Label _statusLabel;
    private readonly Label _countLabel;
    private readonly Label _detailLabel;
    private readonly Label _importSummaryLabel;
    private readonly Image _texturePreview;
    private readonly CollectionView _assetList;
    private readonly CollectionView _exportList;
    private readonly ObservableCollection<string> _assetPaths = [];
    private readonly ObservableCollection<ExportRow> _exports = [];
    private readonly Button _scanButton;
    private readonly Button _inspectButton;
    private readonly Button _exportButton;
    private readonly Button _batchExportButton;
    private readonly Button _researchButton;
    private readonly Button _previewButton;
    private readonly Button _shareButton;
    private readonly Button _clearImportsButton;
    private readonly Button _clearExportsButton;

    private DefaultFileProvider? _provider;
    private ExportRow? _selectedExport;
    private string? _latestExportPath;
    private string? _latestModelPath;
    private bool _working;

    private sealed record ExportRow(string Display, string ObjectPath, string ObjectName, string ClassName);

    public MainPage()
    {
        Title = "UE Archive Explorer";
        BackgroundColor = Color.FromArgb("#0D120E");

        var heading = new Label
        {
            Text = "UE ARCHIVE EXPLORER",
            FontSize = 23,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#8DFF75")
        };

        var subtitle = new Label
        {
            Text = "UNREAL ENGINE PACKAGE LAB · ANDROID",
            FontSize = 11,
            CharacterSpacing = 1.4,
            TextColor = Color.FromArgb("#9DAA9D")
        };

        var info = new Label
        {
            Text = "Explora las carpetas del teléfono desde la propia app, importa archivos PAK e IoStore y exporta recursos compatibles.",
            FontSize = 13,
            TextColor = Color.FromArgb("#D4DDD2")
        };

        var pickButton = MakeButton("ABRIR EXPLORADOR DE ARCHIVOS", "#78D95F", "#0A1408");
        pickButton.Clicked += async (_, _) => await PickFilesAsync();

        var localShareButton = MakeButton("COMPARTIR ARCHIVO GRANDE POR WI-FI", "#25475C");
        localShareButton.Clicked += async (_, _) => await Navigation.PushAsync(new LocalSharePage());

        _clearImportsButton = MakeButton("Vaciar archivos importados", "#263328");
        _clearImportsButton.Clicked += async (_, _) => await ClearImportsAsync();

        _importSummaryLabel = new Label
        {
            Text = "No hay archivos importados.",
            FontSize = 11,
            TextColor = Color.FromArgb("#AEB9AE")
        };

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
            Placeholder = "Clave AES (opcional, 64 caracteres hex)",
            IsPassword = true,
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#9BA99B"),
            BackgroundColor = Color.FromArgb("#202820")
        };

        _aesGuidEntry = new Entry
        {
            Placeholder = "GUID AES (opcional; vacío = GUID cero)",
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#9BA99B"),
            BackgroundColor = Color.FromArgb("#202820")
        };

        _scanButton = MakeButton("MONTAR ARCHIVOS Y LEER ÍNDICE", "#293B2A");
        _scanButton.Clicked += async (_, _) => await ScanArchivesAsync();

        _statusLabel = new Label
        {
            Text = "Estado: importa los archivos relacionados del mismo juego.",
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
            Placeholder = "Buscar Ben, Kevin, Gwen, Mesh, Texture…",
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#9BA99B"),
            BackgroundColor = Color.FromArgb("#202820")
        };
        _searchBar.TextChanged += (_, _) => ApplyAssetFilter();

        _assetList = new CollectionView
        {
            ItemsSource = _assetPaths,
            SelectionMode = SelectionMode.Single,
            HeightRequest = 245,
            EmptyView = new Label
            {
                Text = "Todavía no hay paquetes. Monta primero los archivos.",
                TextColor = Colors.LightGray,
                Padding = 12
            },
            ItemTemplate = new DataTemplate(() =>
            {
                var label = new Label
                {
                    FontSize = 11,
                    TextColor = Color.FromArgb("#E0E8DF"),
                    Margin = new Thickness(8, 7),
                    LineBreakMode = LineBreakMode.TailTruncation
                };
                label.SetBinding(Label.TextProperty, ".");
                return new Border
                {
                    Stroke = Color.FromArgb("#344234"),
                    StrokeThickness = 1,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 },
                    Padding = 2,
                    Margin = new Thickness(0, 2),
                    Content = label
                };
            })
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
            HeightRequest = 220,
            EmptyView = new Label
            {
                Text = "Selecciona un paquete para mostrar sus objetos.",
                TextColor = Colors.LightGray,
                Padding = 12
            },
            ItemTemplate = new DataTemplate(() =>
            {
                var label = new Label
                {
                    FontSize = 12,
                    TextColor = Color.FromArgb("#E0E8DF"),
                    Margin = new Thickness(8, 7),
                    LineBreakMode = LineBreakMode.TailTruncation
                };
                label.SetBinding(Label.TextProperty, nameof(ExportRow.Display));
                return new Border
                {
                    Stroke = Color.FromArgb("#344234"),
                    StrokeThickness = 1,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 },
                    Padding = 2,
                    Margin = new Thickness(0, 2),
                    Content = label
                };
            })
        };
        _inspectButton = MakeButton("VER DETALLES DEL OBJETO", "#304634");
        _inspectButton.IsEnabled = false;
        _inspectButton.Clicked += async (_, _) => await InspectSelectedAsync();

        _exportButton = MakeButton("EXPORTAR OBJETO SELECCIONADO", "#3A4E38");
        _exportButton.IsEnabled = false;
        _exportButton.Clicked += async (_, _) => await ExportSelectedAsync();

        _exportList.SelectionChanged += (_, e) =>
        {
            _selectedExport = e.CurrentSelection.FirstOrDefault() as ExportRow;
            _inspectButton.IsEnabled = _selectedExport is not null;
            _exportButton.IsEnabled = _selectedExport is not null && IsExportable(_selectedExport.ClassName);
        };

        _batchExportButton = MakeButton("EXPORTAR TODOS LOS COMPATIBLES (MÁX. 100)", "#25475C");
        _batchExportButton.IsEnabled = false;
        _batchExportButton.Clicked += async (_, _) => await ExportCompatibleAsync();

        _researchButton = MakeButton("INVESTIGADOR AUTÓNOMO · ANALIZAR TODO", "#456137");
        _researchButton.IsEnabled = false;
        _researchButton.Clicked += async (_, _) => await OpenAutonomousResearchAsync();

        _detailLabel = new Label
        {
            Text = "Los detalles y resultados de exportación aparecerán aquí.",
            FontSize = 12,
            TextColor = Color.FromArgb("#D4DDD2")
        };

        _texturePreview = new Image
        {
            HeightRequest = 230,
            Aspect = Aspect.AspectFit,
            BackgroundColor = Color.FromArgb("#171F17")
        };

        _previewButton = MakeButton("ABRIR VISOR 3D", "#25475C");
        _previewButton.IsEnabled = false;
        _previewButton.Clicked += async (_, _) => await PreviewLatestModelAsync();

        _shareButton = MakeButton("COMPARTIR ÚLTIMO ARCHIVO EXPORTADO", "#25475C");
        _shareButton.IsEnabled = false;
        _shareButton.Clicked += async (_, _) => await ShareLatestExportAsync();

        _clearExportsButton = MakeButton("Vaciar exportaciones", "#263328");
        _clearExportsButton.Clicked += async (_, _) => await ClearExportsAsync();

        var footer = new Label
        {
            Text = "Compatibilidad experimental: los resultados dependen de la versión exacta del juego, los mapas .usmap, las claves que tengas autorizadas y los códecs de compresión. El visor muestra geometría estática; aún no reproduce animaciones.",
            FontSize = 11,
            TextColor = Color.FromArgb("#AEB9AE")
        };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(15, 22),
                Spacing = 10,
                Children =
                {
                    heading, subtitle, info, pickButton, localShareButton, _clearImportsButton, _importSummaryLabel,
                    SectionLabel("CONFIGURACIÓN DE UNREAL"),
                    _enginePicker, _aesKeyEntry, _aesGuidEntry, _scanButton,
                    _statusLabel, _countLabel, _searchBar, _assetList,
                    SectionLabel("OBJETOS DEL PAQUETE"),
                    _exportList, _inspectButton, _detailLabel, _exportButton, _batchExportButton, _researchButton,
                    SectionLabel("VISTA PREVIA Y ARCHIVOS"),
                    _texturePreview, _previewButton, _shareButton, _clearExportsButton, footer
                }
            }
        };

        RefreshImportSummary();
    }

    private static Label SectionLabel(string text) => new()
    {
        Text = text,
        TextColor = Color.FromArgb("#8DFF75"),
        FontAttributes = FontAttributes.Bold,
        FontSize = 13,
        CharacterSpacing = 1.0,
        Margin = new Thickness(0, 8, 0, 0)
    };

    private static Button MakeButton(string text, string background, string foreground = "#FFFFFF") => new()
    {
        Text = text,
        BackgroundColor = Color.FromArgb(background),
        TextColor = Color.FromArgb(foreground),
        CornerRadius = 12,
        HeightRequest = 48,
        FontSize = 12,
        FontAttributes = FontAttributes.Bold
    };

    private void RefreshImportSummary()
    {
        try
        {
            Directory.CreateDirectory(_archiveDirectory);
            var files = Directory.EnumerateFiles(_archiveDirectory, "*", SearchOption.AllDirectories).ToList();
            var size = files.Sum(path => new FileInfo(path).Length);
            var typeSummary = files
                .GroupBy(path =>
                {
                    var extension = Path.GetExtension(path).ToLowerInvariant();
                    return string.IsNullOrEmpty(extension) ? "(sin extensión)" : extension;
                })
                .OrderByDescending(group => group.Count())
                .Take(7)
                .Select(group => $"{group.Key}: {group.Count()}")
                .ToList();
            _importSummaryLabel.Text = files.Count == 0
                ? "No hay archivos importados."
                : $"Archivos guardados: {files.Count} · Tamaño: {FormatSize(size)}\n{string.Join(" · ", typeSummary)}";
            _clearImportsButton.IsEnabled = files.Count > 0 && !_working;
            _researchButton.IsEnabled = files.Count > 0 && !_working;
        }
        catch (Exception ex)
        {
            _importSummaryLabel.Text = "No se pudo consultar el almacenamiento: " + ex.Message;
        }
    }

    private static string FormatSize(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB"];
        double size = bytes;
        var unit = 0;
        while (size >= 1024 && unit < units.Length - 1) { size /= 1024; unit++; }
        return $"{size:0.0} {units[unit]}";
    }

    private async Task PickFilesAsync()
    {
        if (_working) return;

#if ANDROID
        if (OperatingSystem.IsAndroidVersionAtLeast(30) && !Android.OS.Environment.IsExternalStorageManager)
        {
            var openSettings = await DisplayAlertAsync(
                "Permiso para explorar el teléfono",
                "Para mostrar tus carpetas y archivos dentro de esta app, Android necesita que concedas el permiso especial «Permitir administrar todos los archivos». La app solo copiará los archivos que selecciones. Android puede seguir bloqueando carpetas protegidas como Android/data y Android/obb.",
                "Abrir ajustes", "Cancelar");

            if (openSettings)
            {
                try
                {
                    var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
                    var intent = new Android.Content.Intent(Android.Provider.Settings.ActionManageAppAllFilesAccessPermission);
                    intent.SetData(Android.Net.Uri.Parse($"package:{AppInfo.PackageName}"));
                    activity?.StartActivity(intent);
                }
                catch (Exception ex)
                {
                    _statusLabel.Text = $"No se pudieron abrir los ajustes de almacenamiento: {ex.Message}";
                }
            }
            return;
        }
#endif

        try
        {
            var browser = new InternalFileBrowserPage();
            await Navigation.PushModalAsync(browser);
            var selectedPaths = await browser.SelectionTask;
            if (selectedPaths is null || selectedPaths.Count == 0) return;

            Directory.CreateDirectory(_archiveDirectory);
#if ANDROID
            var sourceRoot = Path.GetFullPath(Android.OS.Environment.ExternalStorageDirectory?.AbsolutePath ?? "/storage/emulated/0");
#else
            var sourceRoot = Path.GetFullPath(FileSystem.AppDataDirectory);
#endif
            var copied = 0;
            var ignored = 0;
            long copiedBytes = 0;

            foreach (var sourcePath in selectedPaths)
            {
                var fullSourcePath = Path.GetFullPath(sourcePath);
                var relativePath = Path.GetRelativePath(sourceRoot, fullSourcePath);
                if (Path.IsPathRooted(relativePath)
                    || relativePath.Equals("..", StringComparison.Ordinal)
                    || relativePath.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                {
                    ignored++;
                    continue;
                }

                var safeName = Path.GetFileName(fullSourcePath);
                var extension = Path.GetExtension(safeName);
                if (!SupportedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
                {
                    ignored++;
                    continue;
                }

                // Keep the original folder layout: IoStore sidecars (.utoc/.ucas)
                // and files with equal names from different folders must not collide.
                var destination = Path.Combine(_archiveDirectory, relativePath);
                var destinationFolder = Path.GetDirectoryName(destination);
                if (!string.IsNullOrWhiteSpace(destinationFolder))
                    Directory.CreateDirectory(destinationFolder);

                _statusLabel.Text = $"Copiando {safeName}…";
                await using var sourceStream = new FileStream(
                    fullSourcePath, FileMode.Open, FileAccess.Read, FileShare.Read,
                    bufferSize: 1024 * 1024, useAsync: true);
                await using var targetStream = new FileStream(
                    destination, FileMode.Create, FileAccess.Write, FileShare.None,
                    bufferSize: 1024 * 1024, useAsync: true);
                await sourceStream.CopyToAsync(targetStream);
                copiedBytes += targetStream.Length;
                copied++;

                if (extension.Equals(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    _statusLabel.Text = $"Extrayendo archivos Unreal de {safeName}…";
                    var extracted = await ExtractSupportedFilesFromZipAsync(destination);
                    copied += extracted.Count;
                    copiedBytes += extracted.Bytes;
                }
            }

            _provider = null;
            _assetPaths.Clear();
            _exports.Clear();
            _selectedExport = null;
            _batchExportButton.IsEnabled = false;
            _inspectButton.IsEnabled = false;
            _exportButton.IsEnabled = false;
            _statusLabel.Text = $"Importación terminada: {copied} archivo(s), {ignored} omitido(s).";
            _detailLabel.Text = "Vuelve a montar el índice después de importar archivos nuevos.";
            RefreshImportSummary();
            if (copied == 0)
                await DisplayAlertAsync("Sin archivos compatibles", "No se importó ningún archivo de las extensiones admitidas.", "OK");
            else
            {
                _importSummaryLabel.Text += $" · Última importación: {FormatSize(copiedBytes)}";
                _statusLabel.Text = "Archivos copiados. Iniciando el análisis de Unreal…";
                await ScanArchivesAsync();
            }
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"No se pudieron importar los archivos: {ex.Message}";
        }
    }


    private async Task<(int Count, long Bytes)> ExtractSupportedFilesFromZipAsync(string zipPath)
    {
        const int maxEntries = 20000;
        const long maxExtractedBytes = 8L * 1024 * 1024 * 1024;
        var destinationRoot = Path.Combine(_archiveDirectory, "ZIP_" + Path.GetFileNameWithoutExtension(zipPath));
        Directory.CreateDirectory(destinationRoot);

        var count = 0;
        long totalBytes = 0;
        using var archive = ZipFile.OpenRead(zipPath);
        if (archive.Entries.Count > maxEntries)
            throw new InvalidOperationException($"El ZIP contiene demasiadas entradas ({archive.Entries.Count}). Límite: {maxEntries}.");

        foreach (var entry in archive.Entries)
        {
            if (string.IsNullOrEmpty(entry.Name)) continue;
            var extension = Path.GetExtension(entry.Name);
            if (!SupportedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase)
                || extension.Equals(".zip", StringComparison.OrdinalIgnoreCase))
                continue;

            var relative = entry.FullName.Replace('/', Path.DirectorySeparatorChar)
                                         .Replace('\\', Path.DirectorySeparatorChar);
            if (Path.IsPathRooted(relative)
                || relative.Split(Path.DirectorySeparatorChar).Any(part => part == ".."))
                continue;

            if (entry.Length < 0 || totalBytes + entry.Length > maxExtractedBytes)
                throw new InvalidOperationException("El contenido del ZIP supera el límite seguro de extracción de 8 GB.");

            var outputPath = Path.GetFullPath(Path.Combine(destinationRoot, relative));
            var rootPath = Path.GetFullPath(destinationRoot)
                               .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!outputPath.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
                continue;

            var folder = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);

            _statusLabel.Text = $"Extrayendo {Path.GetFileName(entry.FullName)}…";
            await using var input = entry.Open();
            await using var output = new FileStream(
                outputPath, FileMode.Create, FileAccess.Write, FileShare.None,
                bufferSize: 1024 * 1024, useAsync: true);
            await input.CopyToAsync(output);
            totalBytes += output.Length;
            count++;
        }

        return (count, totalBytes);
    }

    private async Task ClearImportsAsync()
    {
        if (_working) return;
        var confirm = await DisplayAlertAsync(
            "Vaciar archivos importados",
            "Se eliminarán las copias guardadas dentro de esta app. Los archivos originales de tu teléfono no se borrarán.",
            "Vaciar", "Cancelar");
        if (!confirm) return;

        try
        {
            if (Directory.Exists(_archiveDirectory))
                Directory.Delete(_archiveDirectory, recursive: true);
            Directory.CreateDirectory(_archiveDirectory);

            _provider = null;
            _assetPaths.Clear();
            _exports.Clear();
            _selectedExport = null;
            _batchExportButton.IsEnabled = false;
            _inspectButton.IsEnabled = false;
            _exportButton.IsEnabled = false;
            _statusLabel.Text = "Archivos importados eliminados.";
            _detailLabel.Text = "Importa los archivos de un solo juego antes de montar el índice.";
            RefreshImportSummary();
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"No se pudieron eliminar los archivos: {ex.Message}";
        }
    }

    private static (string Key, FGuid Guid) ParseAesConfiguration(string? keyText, string? guidText)
    {
        var key = keyText?.Trim() ?? "";
        var guid = guidText?.Trim() ?? "";
        if (key.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) key = key[2..];
        if (key.Length != 64 || !key.All(Uri.IsHexDigit))
            throw new InvalidOperationException("La clave AES debe tener exactamente 64 caracteres hexadecimales.");

        FGuid parsedGuid = default;
        if (!string.IsNullOrWhiteSpace(guid))
        {
            var compact = guid.Replace("-", "").Replace("{", "").Replace("}", "").Replace("(", "").Replace(")", "").Trim();
            if (compact.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) compact = compact[2..];
            if (compact.Length != 32 || !compact.All(Uri.IsHexDigit))
                throw new InvalidOperationException("El GUID AES debe tener 32 caracteres hexadecimales o formato GUID estándar.");
            parsedGuid = new FGuid(compact);
        }

        return ("0x" + key, parsedGuid);
    }

    private async Task ScanArchivesAsync()
    {
        if (_working) return;
        if (!Directory.Exists(_archiveDirectory) || !Directory.EnumerateFiles(_archiveDirectory, "*", SearchOption.AllDirectories).Any())
        {
            _statusLabel.Text = "Primero importa los archivos del juego.";
            return;
        }

        string? aesKey = null;
        FGuid aesGuid = default;
        var aesGuidWasProvided = !string.IsNullOrWhiteSpace(_aesGuidEntry.Text);
        if (!string.IsNullOrWhiteSpace(_aesKeyEntry.Text))
        {
            try
            {
                var parsed = ParseAesConfiguration(_aesKeyEntry.Text, _aesGuidEntry.Text);
                aesKey = parsed.Key;
                aesGuid = parsed.Guid;
            }
            catch (Exception ex)
            {
                _statusLabel.Text = ex.Message;
                return;
            }
        }
        else if (aesGuidWasProvided)
        {
            _statusLabel.Text = "Escribe también la clave AES; el GUID solo no permite montar el contenedor.";
            return;
        }

        _working = true;
        _scanButton.IsEnabled = false;
        _statusLabel.Text = "Analizando archivos y montando contenedores Unreal…";
        _assetPaths.Clear();
        _exports.Clear();
        _provider = null;

        try
        {
            var engineName = _enginePicker.SelectedItem?.ToString() ?? "GAME_UE5_3";
            var result = await Task.Run(() =>
            {
                if (!Enum.TryParse<EGame>(engineName, out var game))
                    throw new InvalidOperationException($"Versión Unreal no reconocida: {engineName}");

                var provider = new DefaultFileProvider(
                    _archiveDirectory,
                    SearchOption.AllDirectories,
                    new VersionContainer(game),
                    StringComparer.OrdinalIgnoreCase);

                var mappingFile = Directory.EnumerateFiles(_archiveDirectory, "*.usmap", SearchOption.AllDirectories).FirstOrDefault();
                if (mappingFile is not null)
                    provider.MappingsContainer = new FileUsmapTypeMappingsProvider(mappingFile);

                provider.Initialize();

                // CUE4Parse exposes the encryption GUIDs discovered in the UTOC/PAK headers.
                // When the user supplied one AES key but no GUID, use the sole discovered GUID
                // rather than silently submitting the key against the all-zero GUID.
                var discoveredGuids = provider.RequiredKeys.ToList();
                var submittedKeys = 0;
                var keyGuidUsed = (FGuid?)null;
                if (aesKey is not null)
                {
                    if (!aesGuidWasProvided && discoveredGuids.Count == 1)
                        aesGuid = discoveredGuids[0];

                    if (aesGuidWasProvided || discoveredGuids.Count <= 1)
                    {
                        keyGuidUsed = aesGuid;
                        submittedKeys = provider.SubmitKey(aesGuid, new FAesKey(aesKey));
                    }
                }

                // Mount archives that are not encrypted (or that were unlocked by the
                // supplied key), then let CUE4Parse validate mounted .ini metadata.
                var mountedWithoutKey = provider.Mount();
                provider.PostMount();

                var paths = provider.Files.Values
                    .Where(x => x.Path.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase)
                             || x.Path.EndsWith(".umap", StringComparison.OrdinalIgnoreCase))
                    .Select(x => x.Path)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var readers = provider.MountedVfs
                    .Concat(provider.UnloadedVfs)
                    .Select(reader =>
                        $"{reader.Name} | {(reader.IsEncrypted ? "cifrado" : "sin cifrar")} | índice: {(reader.HasDirectoryIndex ? "sí" : "no")} | GUID: {reader.EncryptionKeyGuid}")
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var remainingGuids = provider.RequiredKeys.Select(x => x.ToString()).ToList();
                var fileSummary = Directory.EnumerateFiles(_archiveDirectory, "*", SearchOption.AllDirectories)
                    .Select(path =>
                    {
                        var file = new FileInfo(path);
                        var extension = file.Extension.ToLowerInvariant();
                        return (extension is ".pak" or ".utoc" or ".ucas")
                            ? $"{file.Name} — {FormatSize(file.Length)}"
                            : null;
                    })
                    .Where(x => x is not null)
                    .Cast<string>()
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                // RegisterVfs logs and skips malformed UTOCs internally. If no reader was
                // registered, probe each UTOC directly so the app can show the actual error
                // (for example, a missing UCAS companion or an unsupported/corrupt TOC).
                var tocChecks = new List<string>();
                if (readers.Count == 0)
                {
                    foreach (var tocPath in Directory.EnumerateFiles(_archiveDirectory, "*.utoc", SearchOption.AllDirectories))
                    {
                        try
                        {
                            using var probe = new IoStoreReader(
                                new FileInfo(tocPath),
                                versions: new VersionContainer(game));

                            var companionPath = Path.ChangeExtension(tocPath, ".ucas");
                            var companion = File.Exists(companionPath)
                                ? $"UCAS localizado ({FormatSize(new FileInfo(companionPath).Length)})"
                                : "NO SE ENCONTRÓ el UCAS compañero";

                            tocChecks.Add(
                                $"{Path.GetFileName(tocPath)}: cabecera leída; {companion}; " +
                                $"cifrado: {(probe.IsEncrypted ? "sí" : "no")}; " +
                                $"índice: {(probe.HasDirectoryIndex ? "sí" : "no")}; " +
                                $"GUID: {probe.EncryptionKeyGuid}");
                        }
                        catch (Exception ex)
                        {
                            tocChecks.Add(
                                $"{Path.GetFileName(tocPath)}: ERROR {ex.GetType().Name}: {ex.GetBaseException().Message}");
                        }
                    }
                }

                return (
                    provider,
                    paths,
                    submittedKeys,
                    mountedWithoutKey,
                    hasMapping: mappingFile is not null,
                    indexedFiles: provider.Files.Count,
                    mountedReaders: provider.MountedVfs.Count,
                    unloadedReaders: provider.UnloadedVfs.Count,
                    discoveredGuids: discoveredGuids.Select(x => x.ToString()).ToList(),
                    remainingGuids,
                    keyGuidUsed: keyGuidUsed?.ToString(),
                    readers,
                    fileSummary,
                    tocChecks);
            });

            _provider = result.provider;
            foreach (var path in result.paths) _assetPaths.Add(path);

            var importedFiles = Directory.EnumerateFiles(_archiveDirectory, "*", SearchOption.AllDirectories).ToList();
            var pakCount = importedFiles.Count(path => Path.GetExtension(path).Equals(".pak", StringComparison.OrdinalIgnoreCase));
            var utocCount = importedFiles.Count(path => Path.GetExtension(path).Equals(".utoc", StringComparison.OrdinalIgnoreCase));
            var ucasCount = importedFiles.Count(path => Path.GetExtension(path).Equals(".ucas", StringComparison.OrdinalIgnoreCase));
            var loosePackageCount = importedFiles.Count(path =>
                Path.GetExtension(path).Equals(".uasset", StringComparison.OrdinalIgnoreCase)
                || Path.GetExtension(path).Equals(".umap", StringComparison.OrdinalIgnoreCase));

            _countLabel.Text =
                $"Paquetes detectados: {_assetPaths.Count:N0} · Archivos indexados: {result.indexedFiles:N0}";

            var diagnostics = new List<string>
            {
                $"Archivos del contenedor: {pakCount} PAK · {utocCount} UTOC · {ucasCount} UCAS.",
                $"Lectores registrados: {result.mountedReaders + result.unloadedReaders} · Montados: {result.mountedReaders} · Pendientes: {result.unloadedReaders}.",
                $"Archivos sueltos UASSET/UMAP: {loosePackageCount}."
            };

            if (result.discoveredGuids.Count > 0)
                diagnostics.Add("GUID AES detectados: " + string.Join(", ", result.discoveredGuids));
            if (result.remainingGuids.Count > 0)
                diagnostics.Add("GUID AES todavía bloqueados: " + string.Join(", ", result.remainingGuids));
            if (result.keyGuidUsed is not null)
                diagnostics.Add("GUID usado para la clave introducida: " + result.keyGuidUsed);
            if (result.hasMapping)
                diagnostics.Add("Mapa .usmap cargado.");
            diagnostics.Add("Archivos encontrados:");
            diagnostics.AddRange(result.fileSummary);
            if (result.readers.Count > 0)
            {
                diagnostics.Add("Detalle de contenedores:");
                diagnostics.AddRange(result.readers);
            }
            if (result.tocChecks.Count > 0)
            {
                diagnostics.Add("Prueba directa de UTOC:");
                diagnostics.AddRange(result.tocChecks);
            }

            _detailLabel.Text = string.Join(Environment.NewLine, diagnostics);

            if (_assetPaths.Count == 0)
            {
                if (result.remainingGuids.Count > 0)
                {
                    _statusLabel.Text =
                        "Se detectó contenido cifrado. Para leerlo se necesita una clave AES autorizada que corresponda a uno de los GUID mostrados en el diagnóstico.";
                }
                else if (result.mountedReaders + result.unloadedReaders == 0)
                {
                    _statusLabel.Text =
                        "CUE4Parse no registró ningún contenedor. Revisa el diagnóstico: ahora muestra si el UTOC pudo abrir su UCAS compañero y qué error ocurrió.";
                }
                else
                {
                    _statusLabel.Text =
                        $"Se registraron {result.mountedReaders + result.unloadedReaders} contenedor(es), pero el índice quedó vacío. Revisa el detalle de cifrado y del índice.";
                }
            }
            else
            {
                _statusLabel.Text =
                    $"Índice leído: {_assetPaths.Count:N0} paquetes · {result.mountedReaders} contenedor(es) montados." +
                    (result.submittedKeys > 0 ? $" Claves aceptadas: {result.submittedKeys}." : "");
            }

            _batchExportButton.IsEnabled = false;
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"No se pudo leer el índice: {ex.GetType().Name}: {ex.GetBaseException().Message}";
            _detailLabel.Text = ex.ToString();
        }
        finally
        {
            _working = false;
            _scanButton.IsEnabled = true;
            RefreshImportSummary();
        }
    }

    private async Task OpenAutonomousResearchAsync()
    {
        if (_working) return;
        if (!Directory.Exists(_archiveDirectory)
            || !Directory.EnumerateFiles(_archiveDirectory, "*", SearchOption.AllDirectories).Any())
        {
            _statusLabel.Text = "Primero importa los archivos del juego.";
            return;
        }

        var page = new AutonomousResearchPage(
            _provider,
            _archiveDirectory,
            _exportDirectory,
            _enginePicker.SelectedItem?.ToString() ?? "GAME_UE4_27",
            _detailLabel.Text);
        await Navigation.PushAsync(page);
    }

    private void ApplyAssetFilter()
    {
        if (_provider is null) return;
        var query = _searchBar.Text?.Trim();

        var source = _provider.Files.Values.Where(x =>
            (x.Path.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase)
             || x.Path.EndsWith(".umap", StringComparison.OrdinalIgnoreCase))
            && (string.IsNullOrWhiteSpace(query) || x.Path.Contains(query, StringComparison.OrdinalIgnoreCase)));

        var filtered = source.Select(x => x.Path)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .Take(1500)
            .ToList();

        _assetPaths.Clear();
        foreach (var path in filtered) _assetPaths.Add(path);
        _countLabel.Text = $"Resultados: {filtered.Count:N0}" +
            (filtered.Count == 1500 ? " (límite visual de 1,500; afina la búsqueda)" : "");
    }

    private async Task OpenPackageAsync(string path)
    {
        if (_working || _provider is null) return;
        _working = true;
        _exports.Clear();
        _selectedExport = null;
        _inspectButton.IsEnabled = false;
        _exportButton.IsEnabled = false;
        _batchExportButton.IsEnabled = false;
        _texturePreview.Source = null;
        _previewButton.IsEnabled = false;
        _shareButton.IsEnabled = false;
        _detailLabel.Text = "Abriendo paquete y leyendo objetos…";
        _statusLabel.Text = $"Paquete: {Path.GetFileName(path)}";

        try
        {
            var provider = _provider;
            var rows = await Task.Run(() =>
            {
                var package = provider.LoadPackage(path);
                return package.GetExports()
                    .Select(obj =>
                    {
                        var objectName = obj.Name.ToString();
                        var className = obj.GetType().Name;
                        var objectPath = path + "." + objectName;
                        return new ExportRow($"{className}  ·  {objectName}", objectPath, objectName, className);
                    })
                    .OrderBy(x => x.ClassName, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(x => x.ObjectName, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            });

            foreach (var row in rows) _exports.Add(row);
            _batchExportButton.IsEnabled = rows.Any(x => IsExportable(x.ClassName));
            _statusLabel.Text = $"Objetos encontrados en el paquete: {rows.Count}.";
            _detailLabel.Text = rows.Count == 0
                ? "El paquete no contiene exports legibles."
                : $"Hay {rows.Count(x => IsExportable(x.ClassName))} objeto(s) con exportador conocido.";
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"Error al abrir el paquete: {ex.Message}";
            _detailLabel.Text = "Puede requerir otra versión de Unreal, un archivo auxiliar o un mapa .usmap.";
        }
        finally
        {
            _working = false;
        }
    }

    private static bool IsExportable(string className) =>
        className.Contains("Texture", StringComparison.OrdinalIgnoreCase)
        || className.Contains("StaticMesh", StringComparison.OrdinalIgnoreCase)
        || className.Contains("SkeletalMesh", StringComparison.OrdinalIgnoreCase)
        || className.Contains("SkinnedAsset", StringComparison.OrdinalIgnoreCase)
        || className.Contains("AnimSequence", StringComparison.OrdinalIgnoreCase)
        || className.Contains("AnimMontage", StringComparison.OrdinalIgnoreCase)
        || className.Contains("AnimationAsset", StringComparison.OrdinalIgnoreCase)
        || className.Contains("Material", StringComparison.OrdinalIgnoreCase);

    private async Task InspectSelectedAsync()
    {
        if (_working || _provider is null || _selectedExport is null) return;
        _working = true;
        _inspectButton.IsEnabled = false;
        _statusLabel.Text = "Leyendo metadatos del objeto…";

        try
        {
            var provider = _provider;
            var objectPath = _selectedExport.ObjectPath;
            var details = await Task.Run(() => BuildObjectDetails(provider.LoadPackageObject(objectPath)));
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
                     .Take(40))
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
                // Skip lazily loaded or unsupported fields instead of failing the whole inspection.
            }
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string? ReadProperty(object obj, string name)
    {
        try { return Convert.ToString(obj.GetType().GetProperty(name)?.GetValue(obj)); }
        catch { return null; }
    }

    private async Task<List<string>> ExportOneAsync(ExportRow row)
    {
        var provider = _provider ?? throw new InvalidOperationException("Monta el índice antes de exportar.");
        return await Task.Run(async () =>
        {
            var exportObject = provider.LoadPackageObject(row.ObjectPath);
            var className = exportObject.GetType().Name;
            var isAnimation = exportObject is UAnimationAsset
                || className.Contains("AnimSequence", StringComparison.OrdinalIgnoreCase)
                || className.Contains("AnimMontage", StringComparison.OrdinalIgnoreCase)
                || className.Contains("AnimationAsset", StringComparison.OrdinalIgnoreCase);
            if (!IsExportable(className))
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
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (files.Count == 0)
            {
                var errors = string.Join("; ", results.Where(r => r.Error is not null).Select(r => r.Error!.Message));
                throw new IOException("El exportador no produjo archivos. " + errors);
            }

            return files;
        });
    }

    private void ShowExportResults(List<string> files)
    {
        if (files.Count == 0) return;
        _latestExportPath = files[0];
        _latestModelPath = files.FirstOrDefault(x => x.EndsWith(".glb", StringComparison.OrdinalIgnoreCase));

        var png = files.FirstOrDefault(x => x.EndsWith(".png", StringComparison.OrdinalIgnoreCase));
        if (png is not null)
        {
            _texturePreview.Source = ImageSource.FromFile(png);
            _texturePreview.HeightRequest = 260;
        }

        _shareButton.IsEnabled = !string.IsNullOrWhiteSpace(_latestExportPath);
        _previewButton.IsEnabled = !string.IsNullOrWhiteSpace(_latestModelPath);
        _detailLabel.Text = string.Join(Environment.NewLine,
            files.Select(x => $"{Path.GetFileName(x)} · {FormatSize(new FileInfo(x).Length)}"));
    }

    private async Task ExportSelectedAsync()
    {
        if (_working || _provider is null || _selectedExport is null) return;
        _working = true;
        _exportButton.IsEnabled = false;
        _texturePreview.Source = null;
        _latestExportPath = null;
        _latestModelPath = null;
        _previewButton.IsEnabled = false;
        _shareButton.IsEnabled = false;

        try
        {
            _statusLabel.Text = "Preparando exportación…";
            var files = await ExportOneAsync(_selectedExport);
            ShowExportResults(files);
            _statusLabel.Text = $"Exportación completada: {files.Count} archivo(s).";
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"No se pudo exportar: {ex.Message}";
        }
        finally
        {
            _working = false;
            _exportButton.IsEnabled = _selectedExport is not null && IsExportable(_selectedExport.ClassName);
        }
    }

    private async Task ExportCompatibleAsync()
    {
        if (_working || _provider is null) return;
        var rows = _exports.Where(x => IsExportable(x.ClassName)).Take(100).ToList();
        if (rows.Count == 0)
        {
            _statusLabel.Text = "Este paquete no contiene objetos con exportador conocido.";
            return;
        }

        var confirmed = await DisplayAlertAsync(
            "Exportación por lote",
            $"Se intentarán exportar {rows.Count} objetos compatibles, uno por uno. Algunos pueden fallar si necesitan datos auxiliares o formatos no soportados. ¿Continuar?",
            "Exportar", "Cancelar");
        if (!confirmed) return;

        _working = true;
        _batchExportButton.IsEnabled = false;
        _exportButton.IsEnabled = false;
        _previewButton.IsEnabled = false;
        _shareButton.IsEnabled = false;
        var completed = 0;
        var failed = 0;
        var allFiles = new List<string>();

        try
        {
            for (var i = 0; i < rows.Count; i++)
            {
                _statusLabel.Text = $"Exportando {i + 1}/{rows.Count}: {rows[i].ObjectName}";
                try
                {
                    allFiles.AddRange(await ExportOneAsync(rows[i]));
                    completed++;
                }
                catch
                {
                    failed++;
                }
            }

            allFiles = allFiles.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            ShowExportResults(allFiles);
            _statusLabel.Text = $"Lote terminado: {completed} objeto(s) exportados, {failed} con error, {allFiles.Count} archivo(s).";
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"La exportación por lote se interrumpió: {ex.Message}";
        }
        finally
        {
            _working = false;
            _batchExportButton.IsEnabled = _exports.Any(x => IsExportable(x.ClassName));
            _exportButton.IsEnabled = _selectedExport is not null && IsExportable(_selectedExport.ClassName);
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

    private async Task ClearExportsAsync()
    {
        if (_working) return;
        var confirm = await DisplayAlertAsync(
            "Vaciar exportaciones",
            "Se eliminarán únicamente los archivos exportados dentro de esta app.",
            "Vaciar", "Cancelar");
        if (!confirm) return;

        try
        {
            if (Directory.Exists(_exportDirectory))
                foreach (var file in Directory.EnumerateFiles(_exportDirectory, "*", SearchOption.AllDirectories))
                    File.Delete(file);

            _latestExportPath = null;
            _latestModelPath = null;
            _texturePreview.Source = null;
            _previewButton.IsEnabled = false;
            _shareButton.IsEnabled = false;
            _detailLabel.Text = "La carpeta de exportaciones está vacía.";
            _statusLabel.Text = "Exportaciones eliminadas.";
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"No se pudieron limpiar las exportaciones: {ex.Message}";
        }
    }
}
