using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace UEArchiveExplorerMobile;

internal sealed class BrowserEntry : INotifyPropertyChanged
{
    private bool _isSelected;

    public required string FullPath { get; init; }
    public required string Name { get; init; }
    public required bool IsDirectory { get; init; }
    public required bool IsSupported { get; init; }
    public long Size { get; init; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value) return;
            _isSelected = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DisplayText));
        }
    }

    public string DisplayText
    {
        get
        {
            if (IsDirectory) return $"📁  {Name}";
            var mark = IsSelected ? "☑" : "☐";
            var size = Size >= 1024L * 1024 * 1024
                ? $"{Size / (1024d * 1024 * 1024):0.0} GB"
                : Size >= 1024L * 1024
                    ? $"{Size / (1024d * 1024):0.0} MB"
                    : $"{Size / 1024d:0} KB";
            return $"{mark}  {Name}   ·   {size}";
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class InternalFileBrowserPage : ContentPage
{
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pak", ".utoc", ".ucas", ".sig", ".uasset", ".umap", ".uexp",
        ".ubulk", ".uptnl", ".tfc", ".uproject", ".uplugin", ".usmap",
        ".ini", ".locres", ".locmeta", ".bin", ".zip"
    };

    private readonly string _rootDirectory;
    private string _currentDirectory;
    private readonly ObservableCollection<BrowserEntry> _visibleEntries = [];
    private readonly List<BrowserEntry> _currentEntries = [];
    private readonly HashSet<string> _selectedPaths = new(StringComparer.OrdinalIgnoreCase);
    private readonly Label _pathLabel;
    private readonly Label _statusLabel;
    private readonly SearchBar _searchBar;
    private readonly Switch _showAllSwitch;
    private readonly CollectionView _fileList;
    private readonly Button _upButton;
    private readonly Button _importButton;
    private readonly TaskCompletionSource<IReadOnlyList<string>?> _selection =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _finished;

    public Task<IReadOnlyList<string>?> SelectionTask => _selection.Task;

    public InternalFileBrowserPage()
    {
#if ANDROID
        _rootDirectory = Android.OS.Environment.ExternalStorageDirectory?.AbsolutePath ?? "/storage/emulated/0";
#else
        _rootDirectory = FileSystem.AppDataDirectory;
#endif
        _currentDirectory = _rootDirectory;

        Title = "Explorador del teléfono";
        BackgroundColor = Color.FromArgb("#0D120E");

        var heading = new Label
        {
            Text = "EXPLORADOR DEL TELÉFONO",
            FontSize = 20,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#8DFF75")
        };

        _pathLabel = new Label
        {
            Text = _rootDirectory,
            FontSize = 11,
            TextColor = Color.FromArgb("#CAD6C8"),
            LineBreakMode = LineBreakMode.MiddleTruncation
        };

        _upButton = MakeButton("↑ SUBIR", "#263528");
        _upButton.Clicked += async (_, _) => await NavigateUpAsync();

        var rootButton = MakeButton("INICIO", "#263528");
        rootButton.Clicked += async (_, _) => await LoadDirectoryAsync(_rootDirectory);

        var navigationRow = new HorizontalStackLayout
        {
            Spacing = 8,
            Children = { _upButton, rootButton }
        };

        var quickFolders = new HorizontalStackLayout { Spacing = 7 };
        quickFolders.Children.Add(MakeQuickButton("Descargas", "Download"));
        quickFolders.Children.Add(MakeQuickButton("Documentos", "Documents"));
        quickFolders.Children.Add(MakeQuickButton("Imágenes", "Pictures"));
        quickFolders.Children.Add(MakeQuickButton("Android/media", Path.Combine("Android", "media")));

        var quickScroll = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            Content = quickFolders,
            HeightRequest = 46
        };

        _searchBar = new SearchBar
        {
            Placeholder = "Buscar archivos o carpetas…",
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#9BA99B"),
            BackgroundColor = Color.FromArgb("#202820")
        };
        _searchBar.TextChanged += (_, _) => ApplyFilter();

        _showAllSwitch = new Switch { IsToggled = false, OnColor = Color.FromArgb("#78D95F") };
        _showAllSwitch.Toggled += async (_, _) => await LoadDirectoryAsync(_currentDirectory);

        var showAllRow = new HorizontalStackLayout
        {
            Spacing = 9,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                _showAllSwitch,
                new Label
                {
                    Text = "Mostrar todos los archivos (no solo los compatibles)",
                    FontSize = 11,
                    TextColor = Color.FromArgb("#C7D2C5"),
                    VerticalTextAlignment = TextAlignment.Center
                }
            }
        };

        _statusLabel = new Label
        {
            Text = "Abre una carpeta para buscar los archivos del juego.",
            FontSize = 11,
            TextColor = Color.FromArgb("#AEB9AE")
        };

        _fileList = new CollectionView
        {
            ItemsSource = _visibleEntries,
            SelectionMode = SelectionMode.None,
            ItemsLayout = new LinearItemsLayout(ItemsLayoutOrientation.Vertical) { ItemSpacing = 5 },
            EmptyView = new Label
            {
                Text = "Esta carpeta no contiene archivos compatibles. Activa «Mostrar todos» para ver los demás archivos.",
                TextColor = Colors.LightGray,
                Padding = 14,
                FontSize = 12
            },
            ItemTemplate = new DataTemplate(() =>
            {
                var button = new Button
                {
                    BackgroundColor = Color.FromArgb("#1B281C"),
                    TextColor = Color.FromArgb("#E0E8DF"),
                    FontSize = 12,
                    HeightRequest = 48,
                    CornerRadius = 9,
                    Padding = new Thickness(10, 5),
                    HorizontalOptions = LayoutOptions.Fill
                };
                button.SetBinding(Button.TextProperty, nameof(BrowserEntry.DisplayText));
                button.Clicked += async (_, _) =>
                {
                    if (button.BindingContext is BrowserEntry entry)
                        await OnEntryTappedAsync(entry);
                };

                return new Border
                {
                    Stroke = Color.FromArgb("#344234"),
                    StrokeThickness = 1,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 9 },
                    Padding = 1,
                    Content = button
                };
            })
        };

        var selectAllButton = MakeButton("SELECCIONAR COMPATIBLES AQUÍ", "#293B2A");
        selectAllButton.Clicked += (_, _) => SelectAllCompatibleInFolder();

        _importButton = MakeButton("IMPORTAR SELECCIONADOS (0)", "#78D95F", "#0A1408");
        _importButton.IsEnabled = false;
        _importButton.Clicked += async (_, _) => await FinishAsync(true);

        var cancelButton = MakeButton("CANCELAR", "#263328");
        cancelButton.Clicked += async (_, _) => await FinishAsync(false);

        var bottomPanel = new VerticalStackLayout
        {
            Spacing = 7,
            Children =
            {
                selectAllButton,
                _importButton,
                cancelButton
            }
        };

        var topPanel = new VerticalStackLayout
        {
            Spacing = 7,
            Padding = new Thickness(14, 12, 14, 6),
            Children =
            {
                heading,
                _pathLabel,
                navigationRow,
                quickScroll,
                _searchBar,
                showAllRow,
                _statusLabel
            }
        };

        var layout = new Grid
        {
            Padding = new Thickness(12, 4, 12, 12),
            RowSpacing = 8,
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto)
            }
        };
        layout.Add(topPanel, 0, 0);
        layout.Add(_fileList, 0, 1);
        layout.Add(bottomPanel, 0, 2);

        Content = layout;
        _ = LoadDirectoryAsync(_rootDirectory);
    }

    private static Button MakeButton(string text, string background, string foreground = "#FFFFFF") => new()
    {
        Text = text,
        BackgroundColor = Color.FromArgb(background),
        TextColor = Color.FromArgb(foreground),
        CornerRadius = 10,
        HeightRequest = 44,
        FontSize = 11,
        FontAttributes = FontAttributes.Bold,
        Padding = new Thickness(12, 5)
    };

    private Button MakeQuickButton(string label, string relativePath)
    {
        var button = MakeButton(label, "#263528");
        button.Clicked += async (_, _) =>
            await LoadDirectoryAsync(Path.Combine(_rootDirectory, relativePath));
        return button;
    }

    private bool IsInsideRoot(string path)
    {
        var root = Path.GetFullPath(_rootDirectory)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var full = Path.GetFullPath(path);
        return full.Equals(root, StringComparison.OrdinalIgnoreCase)
            || full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    private async Task LoadDirectoryAsync(string directory)
    {
        if (_finished) return;

        try
        {
            var fullPath = Path.GetFullPath(directory);
            if (!IsInsideRoot(fullPath) || !Directory.Exists(fullPath))
            {
                await DisplayAlertAsync("Carpeta no disponible", "No se puede abrir esa carpeta. Puede estar protegida por Android o no existir.", "OK");
                return;
            }

            _currentDirectory = fullPath;
            _pathLabel.Text = fullPath;
            _upButton.IsEnabled = !fullPath.Equals(
                Path.GetFullPath(_rootDirectory).TrimEnd(Path.DirectorySeparatorChar),
                StringComparison.OrdinalIgnoreCase);
            _statusLabel.Text = "Leyendo contenido de la carpeta…";
            _fileList.IsEnabled = false;

            var showAll = _showAllSwitch.IsToggled;
            var entries = await Task.Run(() => ReadEntries(fullPath, showAll));

            _currentEntries.Clear();
            foreach (var entry in entries)
            {
                entry.IsSelected = _selectedPaths.Contains(entry.FullPath);
                _currentEntries.Add(entry);
            }

            ApplyFilter();
            var folders = entries.Count(x => x.IsDirectory);
            var supported = entries.Count(x => !x.IsDirectory && x.IsSupported);
            _statusLabel.Text = $"{folders} carpetas · {supported} archivos compatibles aquí · {_selectedPaths.Count} seleccionados";
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"No se pudo leer esta carpeta: {ex.Message}";
        }
        finally
        {
            _fileList.IsEnabled = true;
            UpdateImportButton();
        }
    }

    private static List<BrowserEntry> ReadEntries(string directory, bool showAll)
    {
        var result = new List<BrowserEntry>();

        string[] directories = [];
        try { directories = Directory.GetDirectories(directory); }
        catch { /* Android or the filesystem may deny access to individual folders. */ }

        foreach (var path in directories.OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
        {
            var name = Path.GetFileName(path);
            if (string.IsNullOrWhiteSpace(name) || name.StartsWith(".", StringComparison.Ordinal)) continue;
            result.Add(new BrowserEntry
            {
                FullPath = path,
                Name = name,
                IsDirectory = true,
                IsSupported = false
            });
        }

        string[] files = [];
        try { files = Directory.GetFiles(directory); }
        catch { /* Continue showing any directories that were readable. */ }

        foreach (var path in files.OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
        {
            var name = Path.GetFileName(path);
            if (string.IsNullOrWhiteSpace(name) || name.StartsWith(".", StringComparison.Ordinal)) continue;
            var supported = SupportedExtensions.Contains(Path.GetExtension(name));
            if (!showAll && !supported) continue;

            long size = 0;
            try { size = new FileInfo(path).Length; } catch { }
            result.Add(new BrowserEntry
            {
                FullPath = path,
                Name = name,
                IsDirectory = false,
                IsSupported = supported,
                Size = size
            });
        }

        return result;
    }

    private async Task OnEntryTappedAsync(BrowserEntry entry)
    {
        if (entry.IsDirectory)
        {
            await LoadDirectoryAsync(entry.FullPath);
            return;
        }

        if (!entry.IsSupported)
        {
            await DisplayAlertAsync("Archivo no compatible", "Este tipo de archivo no se puede importar en la app. Se admiten .pak, .utoc, .ucas, .uasset, .umap, recursos relacionados y archivos .zip estándar que los contengan.", "OK");
            return;
        }

        entry.IsSelected = !entry.IsSelected;
        if (entry.IsSelected) _selectedPaths.Add(entry.FullPath);
        else _selectedPaths.Remove(entry.FullPath);

        _statusLabel.Text = $"{_selectedPaths.Count} archivo(s) seleccionados. Puedes seguir entrando en carpetas.";
        UpdateImportButton();
    }

    private void SelectAllCompatibleInFolder()
    {
        foreach (var entry in _currentEntries.Where(x => !x.IsDirectory && x.IsSupported))
        {
            entry.IsSelected = true;
            _selectedPaths.Add(entry.FullPath);
        }

        UpdateImportButton();
        _statusLabel.Text = $"{_selectedPaths.Count} archivo(s) seleccionados en total.";
    }

    private void ApplyFilter()
    {
        var query = _searchBar.Text?.Trim() ?? "";
        _visibleEntries.Clear();

        foreach (var entry in _currentEntries.Where(x =>
                     string.IsNullOrWhiteSpace(query)
                     || x.Name.Contains(query, StringComparison.OrdinalIgnoreCase)))
            _visibleEntries.Add(entry);
    }

    private void UpdateImportButton()
    {
        _importButton.Text = $"IMPORTAR SELECCIONADOS ({_selectedPaths.Count})";
        _importButton.IsEnabled = _selectedPaths.Count > 0;
    }

    private async Task NavigateUpAsync()
    {
        var root = Path.GetFullPath(_rootDirectory).TrimEnd(Path.DirectorySeparatorChar);
        if (_currentDirectory.Equals(root, StringComparison.OrdinalIgnoreCase)) return;
        var parent = Directory.GetParent(_currentDirectory)?.FullName ?? root;
        await LoadDirectoryAsync(parent);
    }

    private async Task FinishAsync(bool accept)
    {
        if (_finished) return;
        _finished = true;

        IReadOnlyList<string>? selected = accept
            ? _selectedPaths.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray()
            : null;

        try { await Navigation.PopModalAsync(); }
        catch { /* The result is still returned so the caller is not left waiting. */ }

        _selection.TrySetResult(selected);
    }

    protected override bool OnBackButtonPressed()
    {
        _ = FinishAsync(false);
        return true;
    }
}
