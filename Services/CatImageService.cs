namespace mauiblazor_113159.Services;

public class CatImageService
{
	public event Action? OnImagesChanged;

	public List<CatImageInfo> GetSavedImages()
	{
		var images = new List<CatImageInfo>();
		var directory = FileSystem.AppDataDirectory;

		if (!Directory.Exists(directory))
			return images;

		var imageFiles = Directory.GetFiles(directory, "cat_*.*")
			.Where(f => f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
						f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
						f.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
						f.EndsWith(".gif", StringComparison.OrdinalIgnoreCase))
			.OrderByDescending(File.GetCreationTime);

		foreach (var filePath in imageFiles)
		{
			var bytes = File.ReadAllBytes(filePath);
			var base64 = Convert.ToBase64String(bytes);
			var extension = Path.GetExtension(filePath).ToLowerInvariant();
			var mimeType = extension switch
			{
				".png" => "image/png",
				".gif" => "image/gif",
				_ => "image/jpeg"
			};

			images.Add(new CatImageInfo
			{
				FileName = Path.GetFileName(filePath),
				Base64DataUrl = $"data:{mimeType};base64,{base64}",
				CreatedAt = File.GetCreationTime(filePath)
			});
		}

		return images;
	}

	public void NotifyImagesChanged()
	{
		OnImagesChanged?.Invoke();
	}
}

public class CatImageInfo
{
	public string FileName { get; set; } = string.Empty;
	public string Base64DataUrl { get; set; } = string.Empty;
	public DateTime CreatedAt { get; set; }
}
