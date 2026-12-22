using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace UEArchiveExplorerMobile;

/// <summary>
/// Serves exactly one user-selected file over the local Wi-Fi network.
/// No cloud relay, upload endpoint, or Internet-facing tunnel is created.
/// </summary>
public sealed class LocalSharePage : ContentPage
{
    private const int FirstPort = 18765;
    private const int PortAttempts = 8;

    private FileResult? _selectedFile;
    private TcpListener? _listener;
    private CancellationTokenSource? _serverCancellation;
    private string? _token;
    private string? _firstUrl;

    private readonly Label _fileLabel;
    private readonly Label _statusLabel;
    private readonly Label _urlLabel;
    private readonly Button _startButton;
    private readonly Button _copyButton;
    private readonly Button _stopButton;

    public LocalSharePage()
    {
        Title = "Compartir por Wi-Fi";
        BackgroundColor = Color.FromArgb("#0D120E");

        var heading = new Label
        {
            Text = "SERVIDOR LOCAL DE ARCHIVOS",
            FontSize = 21,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#8DFF75")
        };

        var explanation = new Label
        {
            Text = "Selecciona un archivo grande (por ejemplo, Galvan-Windows.ucas) y compártelo con otro dispositivo conectado a la misma red Wi-Fi. El archivo se transmite desde el teléfono; no se copia a un servicio externo.",
            FontSize = 13,
            TextColor = Color.FromArgb("#D4DDD2")
        };

        _fileLabel = new Label
        {
            Text = "Ningún archivo seleccionado.",
            FontSize = 12,
            TextColor = Color.FromArgb("#C9D7C8")
        };

        var chooseButton = MakeButton("ELEGIR ARCHIVO", "#78D95F", "#0A1408");
        chooseButton.Clicked += async (_, _) => await ChooseFileAsync();

        _startButton = MakeButton("INICIAR SERVIDOR LOCAL", "#29452B");
        _startButton.IsEnabled = false;
        _startButton.Clicked += (_, _) => StartServer();

        _urlLabel = new Label
        {
            Text = "El enlace aparecerá aquí cuando el servidor esté activo.",
            FontSize = 12,
            TextColor = Color.FromArgb("#B8C9B6")
        };

        _copyButton = MakeButton("COPIAR ENLACE", "#25475C");
        _copyButton.IsEnabled = false;
        _copyButton.Clicked += async (_, _) => await CopyLinkAsync();

        _stopButton = MakeButton("DETENER SERVIDOR", "#512B2B");
        _stopButton.IsEnabled = false;
        _stopButton.Clicked += (_, _) => StopServer();

        _statusLabel = new Label
        {
            Text = "Estado: detenido.",
            FontSize = 12,
            TextColor = Colors.LightGray
        };

        var safetyNote = new Label
        {
            Text = "SEGURIDAD: el enlace contiene un código aleatorio y solo permite descargar el archivo seleccionado. Compártelo únicamente con alguien de confianza en tu misma Wi-Fi. Mantén esta pantalla abierta y detén el servidor al terminar. ChatGPT en la nube no puede abrir directamente direcciones privadas de tu Wi-Fi.",
            FontSize = 11,
            TextColor = Color.FromArgb("#E4C78A")
        };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16, 22),
                Spacing = 14,
                Children =
                {
                    heading,
                    explanation,
                    new BoxView { HeightRequest = 1, Color = Color.FromArgb("#354335") },
                    _fileLabel,
                    chooseButton,
                    _startButton,
                    _statusLabel,
                    _urlLabel,
                    _copyButton,
                    _stopButton,
                    new BoxView { HeightRequest = 1, Color = Color.FromArgb("#354335") },
                    safetyNote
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

    private async Task ChooseFileAsync()
    {
        try
        {
            var picked = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Selecciona el archivo que compartirás"
            });

            if (picked is null)
                return;

            StopServer();
            _selectedFile = picked;
            var sizeText = "tamaño no disponible";
            try
            {
                await using var previewStream = await picked.OpenReadAsync();
                if (previewStream.CanSeek)
                    sizeText = FormatSize(previewStream.Length);
            }
            catch
            {
                // The file can still be served even if its size is not reported.
            }
            _fileLabel.Text = $"{picked.FileName}\n{sizeText}";
            _statusLabel.Text = "Archivo seleccionado. El servidor aún está detenido.";
            _startButton.IsEnabled = true;
        }
        catch (Exception ex)
        {
            _statusLabel.Text = "No se pudo seleccionar el archivo: " + ex.Message;
        }
    }

    private void StartServer()
    {
        if (_selectedFile is null)
        {
            _statusLabel.Text = "Primero selecciona un archivo.";
            return;
        }

        StopServer();

        var addresses = GetLocalIpv4Addresses();
        if (addresses.Count == 0)
        {
            _statusLabel.Text = "No se encontró una dirección IPv4 de la red. Conecta el teléfono a Wi-Fi e inténtalo otra vez.";
            return;
        }

        TcpListener? listener = null;
        var selectedPort = 0;

        for (var port = FirstPort; port < FirstPort + PortAttempts; port++)
        {
            try
            {
                listener = new TcpListener(IPAddress.Any, port);
                listener.Start(4);
                selectedPort = port;
                break;
            }
            catch (SocketException)
            {
                listener?.Stop();
                listener = null;
            }
        }

        if (listener is null)
        {
            _statusLabel.Text = "No se pudo abrir un puerto local. Cierra otras apps que compartan archivos e inténtalo otra vez.";
            return;
        }

        var activeListener = listener;
        var selectedFile = _selectedFile;
        if (activeListener is null || selectedFile is null)
            return;

        var serverCancellation = new CancellationTokenSource();
        var accessToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
        _listener = activeListener;
        _serverCancellation = serverCancellation;
        _token = accessToken;

        var urls = addresses.Select(address => $"http://{address}:{selectedPort}/file/{accessToken}").ToList();
        _firstUrl = urls[0];
        _urlLabel.Text = "Enlace(s) de descarga:\n" + string.Join("\n", urls);
        _statusLabel.Text = "Servidor activo. El teléfono debe permanecer conectado a esta Wi-Fi y con esta pantalla abierta.";
        _copyButton.IsEnabled = true;
        _stopButton.IsEnabled = true;
        _startButton.IsEnabled = false;

        _ = Task.Run(() => AcceptLoopAsync(activeListener, selectedFile, accessToken, serverCancellation.Token));
    }

    private async Task AcceptLoopAsync(
        TcpListener listener,
        FileResult file,
        string token,
        CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var client = await listener.AcceptTcpClientAsync(cancellationToken);
                _ = HandleClientAsync(client, file, token, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
        catch (SocketException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            MainThread.BeginInvokeOnMainThread(() =>
                _statusLabel.Text = "El servidor se detuvo por un error: " + ex.Message);
        }
    }

    private static async Task HandleClientAsync(
        TcpClient client,
        FileResult file,
        string token,
        CancellationToken cancellationToken)
    {
        using (client)
        {
            try
            {
                var network = client.GetStream();
                using var reader = new StreamReader(network, Encoding.ASCII, false, 1024, leaveOpen: true);
                var requestLine = await reader.ReadLineAsync(cancellationToken);
                if (string.IsNullOrWhiteSpace(requestLine))
                    return;

                var parts = requestLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var isHead = parts.Length >= 3 && parts[0].Equals("HEAD", StringComparison.OrdinalIgnoreCase);
                var isGet = parts.Length >= 3 && parts[0].Equals("GET", StringComparison.OrdinalIgnoreCase);

                string? header;
                while (!string.IsNullOrEmpty(header = await reader.ReadLineAsync(cancellationToken)))
                {
                    // Request headers are intentionally ignored. This endpoint serves one file only.
                }

                if ((!isGet && !isHead) || parts.Length < 3
                    || !string.Equals(parts[1], "/file/" + token, StringComparison.Ordinal))
                {
                    await WriteResponseAsync(network, "404 Not Found", "text/plain; charset=utf-8",
                        "404 - Enlace no válido.", cancellationToken);
                    return;
                }

                await using var input = await file.OpenReadAsync();
                long? length = null;
                if (input.CanSeek)
                {
                    length = input.Length;
                    input.Position = 0;
                }

                var safeFileName = Uri.EscapeDataString(file.FileName);
                var responseHeader = new StringBuilder()
                    .Append("HTTP/1.1 200 OK\r\n")
                    .Append("Content-Type: application/octet-stream\r\n")
                    .Append("Content-Disposition: attachment; filename*=UTF-8''").Append(safeFileName).Append("\r\n")
                    .Append("X-Content-Type-Options: nosniff\r\n")
                    .Append("Cache-Control: no-store\r\n")
                    .Append("Connection: close\r\n");

                if (length.HasValue && length.Value >= 0)
                    responseHeader.Append("Content-Length: ").Append(length.Value).Append("\r\n");

                responseHeader.Append("\r\n");
                var headerBytes = Encoding.ASCII.GetBytes(responseHeader.ToString());
                await network.WriteAsync(headerBytes, cancellationToken);

                if (!isHead)
                    await input.CopyToAsync(network, 128 * 1024, cancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
            catch (IOException)
            {
                // The receiving device closed the connection.
            }
            catch (SocketException)
            {
            }
            catch (Exception ex)
            {
                try
                {
                    await WriteResponseAsync(client.GetStream(), "500 Internal Server Error",
                        "text/plain; charset=utf-8", "No se pudo leer el archivo: " + ex.Message,
                        CancellationToken.None);
                }
                catch
                {
                }
            }
        }
    }

    private static async Task WriteResponseAsync(
        NetworkStream stream,
        string status,
        string contentType,
        string body,
        CancellationToken cancellationToken)
    {
        var bytes = Encoding.UTF8.GetBytes(body);
        var header = Encoding.ASCII.GetBytes(
            $"HTTP/1.1 {status}\r\nContent-Type: {contentType}\r\nContent-Length: {bytes.Length}\r\nConnection: close\r\n\r\n");
        await stream.WriteAsync(header, cancellationToken);
        await stream.WriteAsync(bytes, cancellationToken);
    }

    private async Task CopyLinkAsync()
    {
        if (string.IsNullOrWhiteSpace(_firstUrl))
            return;

        try
        {
            await Clipboard.Default.SetTextAsync(_firstUrl);
            _statusLabel.Text = "Enlace copiado. Envíalo solo a un dispositivo de confianza en la misma Wi-Fi.";
        }
        catch (Exception ex)
        {
            _statusLabel.Text = "No se pudo copiar el enlace: " + ex.Message;
        }
    }

    private static List<string> GetLocalIpv4Addresses()
    {
        try
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(item => item.OperationalStatus == OperationalStatus.Up
                    && item.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .SelectMany(item => item.GetIPProperties().UnicastAddresses)
                .Where(item => item.Address.AddressFamily == AddressFamily.InterNetwork
                    && !IPAddress.IsLoopback(item.Address)
                    && !item.Address.ToString().StartsWith("169.254.", StringComparison.Ordinal))
                .Select(item => item.Address.ToString())
                .Distinct(StringComparer.Ordinal)
                .ToList();
        }
        catch
        {
            return [];
        }
    }

    private void StopServer()
    {
        try { _serverCancellation?.Cancel(); } catch { }
        try { _listener?.Stop(); } catch { }

        _serverCancellation?.Dispose();
        _serverCancellation = null;
        _listener = null;
        _token = null;
        _firstUrl = null;

        if (_copyButton is not null)
            _copyButton.IsEnabled = false;
        if (_stopButton is not null)
            _stopButton.IsEnabled = false;
        if (_startButton is not null)
            _startButton.IsEnabled = _selectedFile is not null;
        if (_urlLabel is not null)
            _urlLabel.Text = "El servidor está detenido.";
        if (_statusLabel is not null)
            _statusLabel.Text = "Estado: detenido.";
    }

    protected override void OnDisappearing()
    {
        StopServer();
        base.OnDisappearing();
    }

    private static string FormatSize(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes;
        var index = 0;
        while (value >= 1024 && index < units.Length - 1)
        {
            value /= 1024;
            index++;
        }
        return $"{value:0.##} {units[index]}";
    }
}
