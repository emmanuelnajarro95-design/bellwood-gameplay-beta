using System.IO.Compression;
using System.Text;
using System.Text.Json;
using CUE4Parse.FileProvider;
using CUE4Parse_Conversion;
using CUE4Parse_Conversion.Options;
using CUE4Parse.UE4.Versions;
using CUE4Parse.UE4.Assets.Exports.Texture;

namespace UEArchiveExplorerMobile;

/// <summary>
/// Runs a local, deterministic investigation over every package currently indexed by CUE4Parse.
/// It does not call an AI service or attempt to decrypt protected content.
/// </summary>
public sealed class AutonomousResearchPage : ContentPage
{
    private const int MaxAutomaticExports = 200;
    private static readonly string[] SearchTerms =
        ["ben", "kevin", "gwen", "max", "vilgax", "galvan", "bellwood", "omn itrix".Replace(" ", "")];

    private readonly DefaultFileProvider? _provider;
    private readonly string _archiveDirectory;
    private readonly string _outputDirectory;
    private readonly string _engineVersion;
    private readonly string _scanDiagnostics;

    private readonly Label _statusLabel;
    private readonly Label _progressLabel;
    private readonly Label _resultsLabel;
    private readonly Button _startButton;
    private readonly Button _shareButton;

    private string? _summaryPath;
    private string? _csvPath;
    private string? _zipPath;
    private bool _working;

    private sealed record ResearchProgress(int Completed, int Total, string Message);
    private sealed record ResearchOutcome(
        string SummaryPath,
        string CsvPath,
        string ZipPath,
        int PackagesFound,
        int PackagesRead,
        int PackagesFailed,
        int ObjectsFound,
        int ExportCandidates,
        int ExportedObjects,
        int ExportFailures,
        int KeywordMatches,
        int LockedGuidCount);

    public AutonomousResearchPage(
        DefaultFileProvider? provider,
        string archiveDirectory,
        string outputDirectory,
        string engineVersion,
        string scanDiagnostics)
    {
        _provider = provider;
        _archiveDirectory = archiveDirectory;
        _outputDirectory = outputDirectory;
        _engineVersion = engineVersion;
        _scanDiagnostics = scanDiagnostics;

        Title = "Investigador autónomo";
        BackgroundColor = Color.FromArgb("#0D120E");

        var heading = new Label
        {
            Text = "INVESTIGADOR AUTÓNOMO",
            FontSize = 22,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#8DFF75")
        };

        var mission = new Label
        {
            Text = "MISIÓN: recorrer todo el índice disponible; registrar paquetes, objetos, clases y recursos; localizar referencias a Ben, Kevin, Gwen, Max y Vilgax; intentar exportar modelos, texturas, materiales y animaciones compatibles; y crear un informe con los archivos encontrados.",
            FontSize = 13,
            TextColor = Color.FromArgb("#D4DDD2")
        };

        var limitation = new Label
        {
            Text = "El análisis se ejecuta en el teléfono. No es un ChatGPT conectado ni una IA que invente interpretaciones: recopila datos reales de CUE4Parse. El catálogo cubre todos los paquetes legibles; la exportación automática se limita a 200 objetos por ejecución para proteger el almacenamiento.",
            FontSize = 11,
            TextColor = Color.FromArgb("#E4C78A")
        };

        _statusLabel = new Label
        {
            Text = _provider is null
                ? "No hay un proveedor montado. Se generará un diagnóstico de los archivos importados."
                : "Proveedor Unreal listo. La investigación recorrerá todos los paquetes indexados.",
            FontSize = 12,
            TextColor = Colors.White
        };

        _progressLabel = new Label
        {
            Text = "Todavía no se ha iniciado la investigación.",
            FontSize = 11,
            TextColor = Color.FromArgb("#AEB9AE")
        };

        _resultsLabel = new Label
        {
            Text = "El informe y el paquete de recursos aparecerán aquí.",
            FontSize = 12,
            TextColor = Color.FromArgb("#D4DDD2")
        };

        _startButton = MakeButton("INICIAR INVESTIGACIÓN COMPLETA", "#78D95F", "#0A1408");
        _startButton.Clicked += async (_, _) => await StartResearchAsync();

        _shareButton = MakeButton("COMPARTIR INFORME Y RECURSOS", "#25475C");
        _shareButton.IsEnabled = false;
        _shareButton.Clicked += async (_, _) => await ShareResearchAsync();

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16, 22),
                Spacing = 12,
                Children =
                {
                    heading,
                    mission,
                    limitation,
                    new BoxView { HeightRequest = 1, Color = Color.FromArgb("#354335") },
                    _statusLabel,
                    _startButton,
                    _progressLabel,
                    _resultsLabel,
                    _shareButton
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
        HeightRequest = 49,
        FontSize = 12,
        FontAttributes = FontAttributes.Bold
    };

    private async Task StartResearchAsync()
    {
        if (_working)
            return;

        _working = true;
        _startButton.IsEnabled = false;
        _shareButton.IsEnabled = false;
        _summaryPath = null;
        _csvPath = null;
        _zipPath = null;
        _statusLabel.Text = "Investigación iniciada. No cierres la app mientras procesa los paquetes.";
        _resultsLabel.Text = "Preparando catálogo…";

        try
        {
            Directory.CreateDirectory(_outputDirectory);
            var progress = new Progress<ResearchProgress>(value =>
            {
                _progressLabel.Text = value.Total > 0
                    ? $"Paquetes: {value.Completed:N0}/{value.Total:N0} · {value.Message}"
                    : value.Message;
            });

            var outcome = await Task.Run(async () => await RunResearchAsync(progress));
            _summaryPath = outcome.SummaryPath;
            _csvPath = outcome.CsvPath;
            _zipPath = outcome.ZipPath;
            _shareButton.IsEnabled = true;

            _statusLabel.Text = "Investigación terminada. Los resultados están guardados en la carpeta de exportaciones.";
            _resultsLabel.Text =
                $"Paquetes indexados: {outcome.PackagesFound:N0}\n" +
                $"Paquetes leídos: {outcome.PackagesRead:N0} · Errores: {outcome.PackagesFailed:N0}\n" +
                $"Objetos catalogados: {outcome.ObjectsFound:N0}\n" +
                $"Objetos exportables detectados: {outcome.ExportCandidates:N0}\n" +
                $"Objetos exportados: {outcome.ExportedObjects:N0} · Fallos: {outcome.ExportFailures:N0}\n" +
                $"Coincidencias de personajes/palabras clave: {outcome.KeywordMatches:N0}\n" +
                $"GUID AES pendientes detectados: {outcome.LockedGuidCount:N0}\n\n" +
                $"Informe: {Path.GetFileName(outcome.SummaryPath)}\n" +
                $"Catálogo: {Path.GetFileName(outcome.CsvPath)}\n" +
                $"Paquete: {Path.GetFileName(outcome.ZipPath)}";
            _progressLabel.Text = "100% · Informe, catálogo CSV y ZIP preparados.";
        }
        catch (Exception ex)
        {
            _statusLabel.Text = "La investigación no pudo completarse: " + ex.GetBaseException().Message;
            _progressLabel.Text = "Se produjo un error. Revisa el mensaje anterior.";
        }
        finally
        {
            _working = false;
            _startButton.IsEnabled = true;
        }
    }

    private async Task<ResearchOutcome> RunResearchAsync(IProgress<ResearchProgress> progress)
    {
        var packagePaths = _provider?.Files.Values
            .Where(file => file.Path.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase)
                        || file.Path.EndsWith(".umap", StringComparison.OrdinalIgnoreCase))
            .Select(file => file.Path)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList() ?? [];

        var sessionName = "investigacion_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var sessionDirectory = Path.Combine(_outputDirectory, sessionName);
        var assetsDirectory = Path.Combine(sessionDirectory, "recursos");
        Directory.CreateDirectory(assetsDirectory);

        var summaryPath = Path.Combine(sessionDirectory, "informe_investigacion.txt");
        var csvPath = Path.Combine(sessionDirectory, "catalogo_completo.csv");
        var manifestPath = Path.Combine(sessionDirectory, "manifest.json");
        var zipPath = sessionDirectory + ".zip";

        var classCounts = new SortedDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var categoryCounts = new SortedDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var keywordMatches = new List<string>();
        var errors = new List<string>();
        var packageFiles = new List<string>();
        var packagesRead = 0;
        var packagesFailed = 0;
        var objectsFound = 0;
        var exportCandidates = 0;
        var exportedObjects = 0;
        var exportFailures = 0;
        var attemptedExports = 0;

        if (Directory.Exists(_archiveDirectory))
        {
            foreach (var filePath in Directory.EnumerateFiles(_archiveDirectory, "*", SearchOption.AllDirectories))
            {
                try
                {
                    var file = new FileInfo(filePath);
                    var extension = file.Extension.ToLowerInvariant();
                    if (extension is ".pak" or ".utoc" or ".ucas" or ".sig" or ".usmap"
                        or ".uasset" or ".umap" or ".uexp" or ".ubulk" or ".uptnl")
                        packageFiles.Add($"{file.Name} | {extension} | {file.Length} bytes");
                }
                catch (Exception ex)
                {
                    errors.Add($"No se pudo leer metadatos de {Path.GetFileName(filePath)}: {ex.Message}");
                }
            }
        }

        progress.Report(new ResearchProgress(0, packagePaths.Count,
            packagePaths.Count == 0
                ? "No hay paquetes legibles; se documentarán los contenedores y el diagnóstico."
                : "Preparando el catálogo completo…"));

        await using (var csv = new StreamWriter(csvPath, false, new UTF8Encoding(true)))
        {
            await csv.WriteLineAsync("Paquete,Objeto,Clase,Categoría,Estado de exportación");

            for (var packageIndex = 0; packageIndex < packagePaths.Count; packageIndex++)
            {
                var packagePath = packagePaths[packageIndex];
                try
                {
                    var package = _provider!.LoadPackage(packagePath);
                    var exports = package.GetExports().ToList();
                    packagesRead++;

                    foreach (var export in exports)
                    {
                        var objectName = export.Name.ToString();
                        var className = export.GetType().Name;
                        var category = GetCategory(className);
                        var objectPath = packagePath + "." + objectName;
                        var exportStatus = "Solo catálogo";

                        objectsFound++;
                        classCounts[className] = classCounts.GetValueOrDefault(className) + 1;
                        categoryCounts[category] = categoryCounts.GetValueOrDefault(category) + 1;

                        var combinedName = packagePath + " " + objectName;
                        var terms = SearchTerms.Where(term =>
                            combinedName.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
                        if (terms.Count > 0 && keywordMatches.Count < 2000)
                            keywordMatches.Add($"{string.Join("/", terms)} | {className} | {objectPath}");

                        if (IsExportable(className))
                        {
                            exportCandidates++;
                            if (attemptedExports < MaxAutomaticExports)
                            {
                                attemptedExports++;
                                try
                                {
                                    var objectFolder = Path.Combine(
                                        assetsDirectory,
                                        $"{attemptedExports:D4}_{SanitizeFileName(objectName)}");
                                    var exportedFiles = await ExportObjectAsync(
                                        _provider!, objectPath, className, objectFolder);
                                    exportedObjects++;
                                    exportStatus = "Exportado: " + exportedFiles.Count + " archivo(s)";
                                }
                                catch (Exception ex)
                                {
                                    exportFailures++;
                                    exportStatus = "Error: " + TrimForCsv(ex.GetBaseException().Message, 180);
                                    if (errors.Count < 300)
                                        errors.Add($"{objectPath}: {ex.GetBaseException().Message}");
                                }
                            }
                            else
                            {
                                exportStatus = "Detectado; límite automático de 200";
                            }
                        }

                        await csv.WriteLineAsync(string.Join(",",
                            Csv(packagePath),
                            Csv(objectName),
                            Csv(className),
                            Csv(category),
                            Csv(exportStatus)));
                    }
                }
                catch (Exception ex)
                {
                    packagesFailed++;
                    var message = ex.GetBaseException().Message;
                    if (errors.Count < 300)
                        errors.Add($"{packagePath}: {message}");
                    await csv.WriteLineAsync(string.Join(",",
                        Csv(packagePath), Csv(""), Csv(""), Csv("Paquete"), Csv("Error: " + TrimForCsv(message, 180))));
                }

                if ((packageIndex + 1) % 5 == 0 || packageIndex + 1 == packagePaths.Count)
                    progress.Report(new ResearchProgress(
                        packageIndex + 1,
                        packagePaths.Count,
                        "Último paquete: " + Path.GetFileName(packagePath)));
            }
        }

        var requiredGuids = _provider?.RequiredKeys.Select(guid => guid.ToString()).ToList() ?? [];
        var readerInfo = new List<string>();
        if (_provider is not null)
        {
            try
            {
                readerInfo = _provider.MountedVfs
                    .Concat(_provider.UnloadedVfs)
                    .Select(reader =>
                        $"{reader.Name} | {(reader.IsEncrypted ? "CIFRADO" : "sin cifrar")} | " +
                        $"índice: {(reader.HasDirectoryIndex ? "sí" : "no")} | GUID: {reader.EncryptionKeyGuid}")
                    .OrderBy(line => line, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }
            catch (Exception ex)
            {
                errors.Add("No se pudo consultar el estado de lectores: " + ex.Message);
            }
        }

        var summaryLines = new List<string>
        {
            "UE ARCHIVE EXPLORER — INFORME DE INVESTIGACIÓN AUTOMÁTICA",
            "Fecha local: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            "Versión de Unreal seleccionada: " + _engineVersion,
            "",
            "RESUMEN",
            $"Paquetes indexados: {packagePaths.Count}",
            $"Paquetes leídos correctamente: {packagesRead}",
            $"Paquetes con error: {packagesFailed}",
            $"Objetos catalogados: {objectsFound}",
            $"Clases exportables detectadas: {exportCandidates}",
            $"Objetos exportados: {exportedObjects}",
            $"Fallos de exportación: {exportFailures}",
            $"Límite de exportación automática: {MaxAutomaticExports}",
            $"Coincidencias de palabras clave: {keywordMatches.Count}",
            $"GUID AES todavía requeridos por CUE4Parse: {requiredGuids.Count}",
            "",
            "ARCHIVOS DE CONTENEDOR IMPORTADOS",
            packageFiles.Count == 0 ? "(ninguno)" : string.Join(Environment.NewLine, packageFiles),
            "",
            "GUID AES DETECTADOS / PENDIENTES",
            requiredGuids.Count == 0 ? "(ninguno reportado por el proveedor)" : string.Join(Environment.NewLine, requiredGuids),
            "",
            "ESTADO DE LECTORES",
            readerInfo.Count == 0 ? "(no hay lectores registrados)" : string.Join(Environment.NewLine, readerInfo),
            "",
            "DIAGNÓSTICO DE LA APLICACIÓN AL MONTAR",
            string.IsNullOrWhiteSpace(_scanDiagnostics) ? "(sin diagnóstico previo)" : _scanDiagnostics,
            "",
            "OBJETOS POR CATEGORÍA",
            categoryCounts.Count == 0
                ? "(sin categorías; no hubo contenido indexado)"
                : string.Join(Environment.NewLine, categoryCounts.Select(pair => $"{pair.Key}: {pair.Value}")),
            "",
            "CLASES MÁS FRECUENTES",
            classCounts.Count == 0
                ? "(sin clases)"
                : string.Join(Environment.NewLine, classCounts.OrderByDescending(pair => pair.Value)
                    .ThenBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
                    .Take(100)
                    .Select(pair => $"{pair.Key}: {pair.Value}")),
            "",
            "COINCIDENCIAS DE PERSONAJES / PALABRAS CLAVE",
            keywordMatches.Count == 0 ? "(no se encontraron coincidencias en nombres de paquetes u objetos)" :
                string.Join(Environment.NewLine, keywordMatches),
            "",
            "ERRORES Y RECURSOS NO LEGIBLES",
            errors.Count == 0 ? "(sin errores registrados)" : string.Join(Environment.NewLine, errors),
            "",
            "NOTA SOBRE CIFRADO",
            "Si un contenedor está cifrado y no se dispone de una clave AES autorizada correspondiente, los recursos internos bloqueados no aparecen en el catálogo ni pueden exportarse. Este informe registra los GUID y el estado que CUE4Parse puede detectar; no intenta eludir el cifrado."
        };

        await File.WriteAllTextAsync(summaryPath, string.Join(Environment.NewLine, summaryLines), new UTF8Encoding(true));

        var manifest = new
        {
            application = "UE Archive Explorer Mobile",
            engineVersion = _engineVersion,
            generatedAt = DateTimeOffset.Now,
            packagesIndexed = packagePaths.Count,
            packagesRead,
            packagesFailed,
            objectsFound,
            exportCandidates,
            exportedObjects,
            exportFailures,
            maxAutomaticExports = MaxAutomaticExports,
            keywordMatches,
            requiredAesGuids = requiredGuids,
            packageFiles,
            categoryCounts,
            classCounts,
            diagnostics = _scanDiagnostics,
            errors
        };
        await File.WriteAllTextAsync(
            manifestPath,
            JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }),
            new UTF8Encoding(false));

        if (File.Exists(zipPath))
            File.Delete(zipPath);
        ZipFile.CreateFromDirectory(sessionDirectory, zipPath, CompressionLevel.Fastest, false);

        progress.Report(new ResearchProgress(
            packagePaths.Count,
            packagePaths.Count,
            "Catálogo y ZIP terminados."));
        return new ResearchOutcome(
            summaryPath,
            csvPath,
            zipPath,
            packagePaths.Count,
            packagesRead,
            packagesFailed,
            objectsFound,
            exportCandidates,
            exportedObjects,
            exportFailures,
            keywordMatches.Count,
            requiredGuids.Count);
    }

    private static async Task<List<string>> ExportObjectAsync(
        DefaultFileProvider provider,
        string objectPath,
        string className,
        string outputFolder)
    {
        var exportObject = provider.LoadPackageObject(objectPath);
        Directory.CreateDirectory(outputFolder);

        var isAnimation = className.Contains("Anim", StringComparison.OrdinalIgnoreCase)
            || className.Contains("Animation", StringComparison.OrdinalIgnoreCase);
        var session = new ExportSession { MaxDegreeOfParallelism = 1 };
        session.Add(exportObject);

        var options = new ExportOptions(
            meshFormat: isAnimation ? EMeshFormat.UEFormat : EMeshFormat.Gltf2,
            texturePlatform: ETexturePlatform.DesktopMobile,
            textureFormat: ETextureFormat.Png,
            exportMaterials: true,
            exportMorphTargets: true);

        var results = await session.RunAsync(outputFolder, options);
        var files = results
            .Where(result => result.Success)
            .SelectMany(result => result.DiskFilePaths ?? Array.Empty<string>())
            .Where(File.Exists)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (files.Count == 0)
        {
            var failure = string.Join("; ", results
                .Where(result => result.Error is not null)
                .Select(result => result.Error!.Message));
            throw new IOException("El exportador no produjo archivos. " + failure);
        }

        return files;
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

    private static string GetCategory(string className)
    {
        if (className.Contains("SkeletalMesh", StringComparison.OrdinalIgnoreCase)
            || className.Contains("SkinnedAsset", StringComparison.OrdinalIgnoreCase)) return "Modelo esquelético";
        if (className.Contains("StaticMesh", StringComparison.OrdinalIgnoreCase)) return "Modelo estático";
        if (className.Contains("Texture", StringComparison.OrdinalIgnoreCase)) return "Textura";
        if (className.Contains("Anim", StringComparison.OrdinalIgnoreCase)) return "Animación";
        if (className.Contains("Material", StringComparison.OrdinalIgnoreCase)) return "Material";
        if (className.Contains("Sound", StringComparison.OrdinalIgnoreCase)
            || className.Contains("Audio", StringComparison.OrdinalIgnoreCase)) return "Audio";
        if (className.Contains("Blueprint", StringComparison.OrdinalIgnoreCase)
            || className.Contains("Widget", StringComparison.OrdinalIgnoreCase)) return "Blueprint / interfaz";
        if (className.Contains("Particle", StringComparison.OrdinalIgnoreCase)
            || className.Contains("Niagara", StringComparison.OrdinalIgnoreCase)) return "Partículas";
        if (className.Contains("DataAsset", StringComparison.OrdinalIgnoreCase)) return "Datos";
        return "Otros";
    }

    private static string Csv(string value) =>
        "\"" + value.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"";

    private static string TrimForCsv(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength] + "…";

    private static string SanitizeFileName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var safe = new string(value.Select(character =>
            invalid.Contains(character) || character is '/' or '\\' ? '_' : character).ToArray()).Trim();
        if (string.IsNullOrWhiteSpace(safe)) safe = "objeto";
        return safe.Length > 55 ? safe[..55] : safe;
    }

    private async Task ShareResearchAsync()
    {
        var paths = new[] { _summaryPath, _csvPath, _zipPath }
            .Where(path => !string.IsNullOrWhiteSpace(path) && File.Exists(path))
            .Cast<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (paths.Count == 0)
            return;

        try
        {
            await Share.Default.RequestAsync(new ShareMultipleFilesRequest
            {
                Title = "Investigación de Unreal Engine",
                Files = paths.Select(path => new ShareFile(path)).ToList()
            });
        }
        catch (Exception ex)
        {
            _statusLabel.Text = "No se pudieron compartir los resultados: " + ex.Message;
        }
    }
}
