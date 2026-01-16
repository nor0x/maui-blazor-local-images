using System.Text.Json;
using mauiblazor_113159.Services;

namespace mauiblazor_113159;

public partial class MainPage : ContentPage
{
	private static readonly HttpClient _httpClient = new();
	private readonly CatImageService _catImageService;

	/// <summary>
	/// The custom host used for intercepted requests.
	/// Requests to https://localfiles/* will be intercepted and served from local storage.
	/// </summary>
	private const string InterceptHost = "localfiles";

	public MainPage(CatImageService catImageService)
	{
		InitializeComponent();
		_catImageService = catImageService;

		// Set up request interception for local file serving
		blazorWebView.WebResourceRequested += OnWebResourceRequested;
	}

	private void OnWebResourceRequested(object? sender, Microsoft.Maui.Controls.WebViewWebResourceRequestedEventArgs e)
	{
		// Only handle requests to our custom host
		if (!e.Uri.Host.Equals(InterceptHost, StringComparison.OrdinalIgnoreCase))
			return;

		// Get the file name from the URL path
		var fileName = Uri.UnescapeDataString(e.Uri.AbsolutePath.TrimStart('/'));
		var filePath = Path.Combine(FileSystem.AppDataDirectory, fileName);

		if (!File.Exists(filePath))
		{
			System.Diagnostics.Debug.WriteLine($"WebResourceRequested: File not found: {filePath}");
			return;
		}

		try
		{
			var bytes = File.ReadAllBytes(filePath);
			var extension = Path.GetExtension(filePath).ToLowerInvariant();
			var mimeType = extension switch
			{
				".png" => "image/png",
				".gif" => "image/gif",
				".webp" => "image/webp",
				_ => "image/jpeg"
			};

			e.SetResponse(200, "OK", mimeType, new MemoryStream(bytes));
			e.Handled = true;
			System.Diagnostics.Debug.WriteLine($"WebResourceRequested: Served {fileName} ({bytes.Length} bytes)");
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"WebResourceRequested: Error serving {fileName}: {ex.Message}");
		}
	}

	private async void OnDownloadCatClicked(object sender, EventArgs e)
	{
		try
		{
			// Fetch random cat image metadata from the API
			var response = await _httpClient.GetStringAsync("https://api.thecatapi.com/v1/images/search");
			var images = JsonSerializer.Deserialize<CatImage[]>(response);

			if (images is null || images.Length == 0)
			{
				await DisplayAlertAsync("Error", "No cat image found.", "OK");
				return;
			}

			var catImage = images[0];
			var imageUrl = catImage.url;

			// Download the image bytes
			var imageBytes = await _httpClient.GetByteArrayAsync(imageUrl);

			// Determine file extension from URL
			var extension = Path.GetExtension(imageUrl);
			if (string.IsNullOrEmpty(extension))
				extension = ".jpg";

			// Save to AppDataDirectory
			var fileName = $"cat_{catImage.id}{extension}";
			var filePath = Path.Combine(FileSystem.AppDataDirectory, fileName);
			await File.WriteAllBytesAsync(filePath, imageBytes);

			// Notify the Blazor component that images have changed
			_catImageService.NotifyImagesChanged();

			await DisplayAlertAsync("Success", $"Cat image saved to:\n{filePath}", "OK");
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Error", $"Failed to download cat image: {ex.Message}", "OK");
		}
	}

	private class CatImage
	{
		public string id { get; set; } = string.Empty;
		public string url { get; set; } = string.Empty;
		public int width { get; set; }
		public int height { get; set; }
	}

	private async void OnDownloadMultipleCatsClicked(object sender, EventArgs e)
	{
		try
		{
			// Get count from Entry
			if (!int.TryParse(downloadCountEntry.Text, out var count) || count < 1)
			{
				await DisplayAlertAsync("Error", "Please enter a valid number (1 or more).", "OK");
				return;
			}

			// API limit is 10 per request, so we may need multiple requests
			var allImages = new List<CatImage>();
			var remaining = count;

			while (remaining > 0)
			{
				var batchSize = Math.Min(remaining, 10);
				var response = await _httpClient.GetStringAsync($"https://api.thecatapi.com/v1/images/search?limit={batchSize}");
				var images = JsonSerializer.Deserialize<CatImage[]>(response);
				if (images != null)
					allImages.AddRange(images);
				remaining -= batchSize;
			}

			if (allImages.Count == 0)
			{
				await DisplayAlertAsync("Error", "No cat images found.", "OK");
				return;
			}

			var downloadTasks = allImages.Select(async catImage =>
			{
				var imageBytes = await _httpClient.GetByteArrayAsync(catImage.url);
				var extension = Path.GetExtension(catImage.url);
				if (string.IsNullOrEmpty(extension))
					extension = ".jpg";

				var fileName = $"cat_{catImage.id}{extension}";
				var filePath = Path.Combine(FileSystem.AppDataDirectory, fileName);
				await File.WriteAllBytesAsync(filePath, imageBytes);
			});

			await Task.WhenAll(downloadTasks);

			_catImageService.NotifyImagesChanged();
			await DisplayAlertAsync("Success", $"Downloaded {allImages.Count} cat images!", "OK");
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Error", $"Failed to download cat images: {ex.Message}", "OK");
		}
	}

	private async void OnClearAllClicked(object sender, EventArgs e)
	{
		try
		{
			var directory = FileSystem.AppDataDirectory;
			var imageFiles = Directory.GetFiles(directory, "cat_*.*")
				.Where(f => f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
							f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
							f.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
							f.EndsWith(".gif", StringComparison.OrdinalIgnoreCase))
				.ToList();

			if (imageFiles.Count == 0)
			{
				await DisplayAlertAsync("Info", "No cat images to delete.", "OK");
				return;
			}

			foreach (var file in imageFiles)
			{
				File.Delete(file);
			}

			_catImageService.NotifyImagesChanged();
			await DisplayAlertAsync("Success", $"Deleted {imageFiles.Count} cat images.", "OK");
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Error", $"Failed to clear images: {ex.Message}", "OK");
		}
	}
}
