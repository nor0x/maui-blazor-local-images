# MAUI Blazor Image Display Comparison

A .NET MAUI Blazor Hybrid application that demonstrates four different approaches for displaying images in Razor components.

## Overview

When building MAUI Blazor applications, there are several ways to display images that are stored locally on the device. This sample app downloads images from the internet and displays them using four different techniques, allowing you to compare their implementation complexity, performance characteristics, and memory usage.

## The Four Approaches

### 1. Base64 Data URLs (`/gallery-base64`)

**How it works:** Images are converted to base64 strings and embedded directly in the `src` attribute of `<img>` tags as data URLs.

```html
<img src="data:image/jpeg;base64,/9j/4AAQSkZJRg..." />
```

**Pros:**
- Simple implementation - no JavaScript interop needed
- No additional servers or infrastructure required
- Works immediately without async loading

**Cons:**
- Memory inefficient - base64 encoding increases size by ~33%
- The entire image data is embedded in the DOM
- Can cause performance issues with many large images
- Not cached by the browser

**Best for:** Small images, icons, thumbnails, or prototyping when simplicity matters most.

---

### 2. Blob URLs (`/gallery-blob`)

**How it works:** Images are converted to JavaScript Blob objects, and temporary blob URLs are created to reference them.

```html
<img src="blob:app://localhost/abc123-def456..." />
```

**Pros:**
- More memory-efficient than base64 - binary data stays as binary
- Browser handles the blob natively
- No network overhead
- No external dependencies or servers

**Cons:**
- Requires JavaScript interop to create blob URLs
- URLs must be revoked when no longer needed to free memory
- Async loading adds complexity
- URLs are temporary and session-specific

**Best for:** Production apps needing good memory efficiency without the overhead of running a server. Great balance of performance and simplicity.

---

### 3. Local HTTP Server (`/gallery-http`)

**How it works:** A lightweight HTTP server (EmbedIO) runs locally and serves images from the app's data directory via standard HTTP URLs.

```html
<img src="http://localhost:5123/cat_image.jpg" />
```

**Pros:**
- Most browser-native approach
- Browser handles caching, loading, and memory management
- Standard HTTP semantics
- Easy debugging - URLs work in any browser

**Cons:**
- Requires running a local HTTP server (resource overhead)
- Additional dependency (EmbedIO)
- Port conflicts are possible
- Platform-specific networking considerations
- Overkill for simple image display scenarios

**Best for:** Scenarios where browser caching is critical, when serving many file types beyond images, or when you need standard HTTP semantics for other reasons.

---

### 4. Request Interception (`/gallery-intercept`) ⭐ Recommended

**How it works:** BlazorWebView's `WebResourceRequested` event intercepts requests to a custom URL scheme (e.g., `https://localfiles/`). The app reads the file from local storage and returns it directly as the response.

```html
<img src="https://localfiles/cat_image.jpg" />
```

```csharp
// In MainPage.xaml.cs
blazorWebView.WebResourceRequested += (sender, e) =>
{
    if (e.Uri.Host.Equals("localfiles", StringComparison.OrdinalIgnoreCase))
    {
        var fileName = e.Uri.AbsolutePath.TrimStart('/');
        var filePath = Path.Combine(FileSystem.AppDataDirectory, fileName);
        var bytes = File.ReadAllBytes(filePath);
        e.SetResponse(200, "OK", "image/jpeg", new MemoryStream(bytes));
        e.Handled = true;
    }
};
```

**Pros:**
- Built into MAUI - no external dependencies
- No JavaScript interop needed
- No embedded HTTP server needed
- No base64 encoding overhead
- Standard URL syntax in your HTML
- You control response headers (caching, etc.)
- Clean, native integration

**Cons:**
- Requires .NET 10 or later (new feature)
- Slightly more setup than base64
- Handler code lives outside Razor components

**Best for:** Production apps on .NET 10+. This is the cleanest solution—combining the simplicity of standard URLs with the efficiency of direct file access and no external dependencies.

---

## Comparison Table

| Feature | Base64 | Blob URL | HTTP Server | Intercept ⭐ |
|---------|--------|----------|-------------|-------------|
| Implementation Complexity | ⭐ Simple | ⭐⭐ Medium | ⭐⭐⭐ Complex | ⭐⭐ Medium |
| Memory Efficiency | ❌ Poor | ✅ Good | ✅ Good | ✅ Good |
| Browser Caching | ❌ No | ❌ No | ✅ Yes | ✅ Yes (controllable) |
| JavaScript Required | ❌ No | ✅ Yes | ❌ No | ❌ No |
| Async Loading | ❌ No | ✅ Yes | ✅ Yes (native) | ✅ Yes (native) |
| Dependencies | None | JS Interop | EmbedIO | None |
| Runtime Overhead | None | Minimal | Server process | Minimal |
| .NET Version | Any | Any | Any | 10+ |
| Production Ready | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes |

## Project Structure

```
├── Components/
│   ├── Layout/
│   │   ├── MainLayout.razor
│   │   └── NavMenu.razor
│   └── Pages/
│       ├── CatGalleryBase64.razor      # Base64 approach
│       ├── CatGalleryBlob.razor        # Blob URL approach
│       ├── CatGalleryHttp.razor        # HTTP server approach
│       └── CatGalleryIntercept.razor   # Request interception approach ⭐
├── Services/
│   ├── CatImageService.cs              # Image storage & retrieval
│   └── LocalFileServer.cs              # EmbedIO HTTP server
├── MainPage.xaml.cs                    # WebResourceRequested handler
└── wwwroot/
    └── index.html                      # Blob URL JS helper
```

## Key Services

### CatImageService

Manages downloading and retrieving cat images from the device's app data directory. Provides:
- `GetSavedImages()` - Returns all saved images with base64 data URLs
- `OnImagesChanged` - Event fired when images are added/removed

### LocalFileServer

A lightweight HTTP server using EmbedIO that serves files from the app's data directory:
- Runs on `http://localhost:5123` by default
- Automatically serves any file from `FileSystem.AppDataDirectory`
- Provides `GetFileUrl(fileName)` for generating URLs

## Getting Started

1. Clone the repository
2. Open in Visual Studio 2022 or later
3. Select your target platform (Windows, Android, iOS, or Mac Catalyst)
4. Run the application
5. Download some cat images using the download button
6. Navigate between the three gallery pages to compare approaches

## Requirements

- .NET 10.0 or later
- Visual Studio 2022 17.x with MAUI workload
- For HTTP approach: EmbedIO NuGet package