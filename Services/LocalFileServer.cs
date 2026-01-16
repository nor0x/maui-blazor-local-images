using EmbedIO;
using EmbedIO.Files;

namespace mauiblazor_113159.Services;

/// <summary>
/// A local HTTP server that serves files from the AppDataDirectory.
/// This allows Blazor WebView to load images via standard HTTP URLs.
/// </summary>
public class LocalFileServer : IDisposable
{
	private WebServer? _server;
	private readonly int _port;
	private bool _isRunning;

	public LocalFileServer(int port = 5123)
	{
		_port = port;
	}

	public string BaseUrl => $"http://localhost:{_port}";

	public bool IsRunning => _isRunning;

	public void Start()
	{
		if (_isRunning)
			return;

		var appDataPath = FileSystem.AppDataDirectory;

		// Ensure the directory exists
		if (!Directory.Exists(appDataPath))
			Directory.CreateDirectory(appDataPath);

		_server = new WebServer(o => o
				.WithUrlPrefix(BaseUrl)
				.WithMode(HttpListenerMode.EmbedIO))
			.WithStaticFolder("/", appDataPath, false, m => m
				.WithContentCaching(false)); // Disable caching so new images show immediately

		_server.StateChanged += (s, e) =>
		{
			System.Diagnostics.Debug.WriteLine($"LocalFileServer: {e.NewState}");
		};

		_server.RunAsync();
		_isRunning = true;
	}

	public void Stop()
	{
		if (!_isRunning)
			return;

		_server?.Dispose();
		_server = null;
		_isRunning = false;
	}

	public string GetFileUrl(string fileName)
	{
		return $"{BaseUrl}/{Uri.EscapeDataString(fileName)}";
	}

	public void Dispose()
	{
		Stop();
	}
}
