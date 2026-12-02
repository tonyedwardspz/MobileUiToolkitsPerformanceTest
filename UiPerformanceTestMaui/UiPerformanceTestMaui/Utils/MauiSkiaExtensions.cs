#nullable enable

using DrawnUi.Draw;
using Microsoft.Maui.Controls;
using SkiaSharp;

namespace UiPerformanceTestMaui.Utils;

public static class MauiSkiaExtensions
{
    public const string NoPhotoFileName = "no_photo.png";

    /// <summary>
    /// Font registered in <c>MauiProgram</c> and set on every <see cref="Label"/> by the implicit style,
    /// so the reference MAUI Controls grid renders with it. Bold text uses it with synthetic bold.
    /// </summary>
    public const string RegularFontAlias = "OpenSansRegular";

    public const string RegularFontFileName = "OpenSans-Regular.ttf";

    private static SKTypeface? _regularTypeface;

    /// <summary>
    /// SkiaSharp typeface for <see cref="RegularFontFileName"/>, loaded once from the app package.
    /// Combine with <see cref="SKFont.Embolden"/> for the synthetic bold used by platform labels.
    /// </summary>
    public static SKTypeface RegularTypeface
    {
        get
        {
            lock (CacheLock)
            {
                if (_regularTypeface is null)
                {
                    var bytes = TryLoadBytesFromAppPackage(RegularFontFileName);
                    _regularTypeface = (bytes is null ? null : SKTypeface.FromData(SKData.CreateCopy(bytes)))
                                       ?? SKTypeface.Default;
                }

                return _regularTypeface;
            }
        }
    }

    /// <summary>
    /// Creates an <see cref="SKFont"/> matching a platform <see cref="Label"/> that uses
    /// <see cref="RegularFontAlias"/>: same typeface, synthetic bold when <paramref name="bold"/> is set.
    /// </summary>
    public static SKFont CreateLabelFont(float size, bool bold) =>
        new(RegularTypeface, size)
        {
            Embolden = bold,
            // Text is laid out in logical units (14pt) and drawn through a canvas scale; hinted metrics at
            // that small size round every advance and make lines wider than the platform label's.
            LinearMetrics = true,
            Hinting = SKFontHinting.None,
            Subpixel = true,
            Edging = SKFontEdging.Antialias,
        };

    private static readonly Dictionary<string, byte[]> ByteCache = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, SKBitmap> ImageCache = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, SKImage> SkImageCache = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, ImageSource> ImageSourceCache = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, ImageSource> FileImageSourceCache = new(StringComparer.Ordinal);
    private static readonly object CacheLock = new();

    /// <summary>
    /// Shared MAUI <see cref="ImageSource"/> for <see cref="NoPhotoFileName"/>, loaded once and reused.
    /// </summary>
    public static ImageSource NoPhotoImageSource =>
        GetOrCreateMauiImageSource(NoPhotoFileName) ?? ImageSource.FromFile(NoPhotoFileName);

    /// <summary>
    /// Returns cached image bytes, loading from the app package or platform bundle on first access.
    /// </summary>
    /// <param name="fileName">Image file name, such as <see cref="NoPhotoFileName"/>.</param>
    /// <returns>Encoded image bytes, or <see langword="null"/> when the asset cannot be resolved.</returns>
    public static byte[]? GetOrLoadPlatformImageBytes(string fileName)
    {
        lock (CacheLock)
        {
            return GetOrLoadPlatformImageBytesUnlocked(fileName);
        }
    }

    /// <summary>
    /// Returns a cached platform image bitmap, loading it on first access.
    /// </summary>
    /// <param name="fileName">Image file name, such as <see cref="NoPhotoFileName"/>.</param>
    /// <returns>A shared <see cref="SKBitmap"/> instance, or <see langword="null"/> when the asset cannot be resolved.</returns>
    public static SKBitmap? GetOrLoadPlatformImageBitmap(string fileName)
    {
        lock (CacheLock)
        {
            if (ImageCache.TryGetValue(fileName, out var cached))
            {
                return cached;
            }

            var bytes = GetOrLoadPlatformImageBytesUnlocked(fileName);
            if (bytes is null)
            {
                return null;
            }

            var bitmap = SKBitmap.Decode(bytes);
            if (bitmap is not null)
            {
                ImageCache[fileName] = bitmap;
            }

            return bitmap;
        }
    }

    /// <summary>
    /// Returns a shared, immutable <see cref="SKImage"/> created once from the cached platform bitmap.
    /// </summary>
    /// <param name="fileName">Image file name, such as <see cref="NoPhotoFileName"/>.</param>
    /// <returns>A shared <see cref="SKImage"/> instance, or <see langword="null"/> when the asset cannot be resolved.</returns>
    public static SKImage? GetOrCreatePlatformImage(string fileName)
    {
        lock (CacheLock)
        {
            if (SkImageCache.TryGetValue(fileName, out var cached))
            {
                return cached;
            }
        }

        var bitmap = GetOrLoadPlatformImageBitmap(fileName);
        if (bitmap is null)
        {
            return null;
        }

        lock (CacheLock)
        {
            if (!SkImageCache.TryGetValue(fileName, out var image))
            {
                image = SKImage.FromBitmap(bitmap);
                SkImageCache[fileName] = image;
            }

            return image;
        }
    }

    /// <summary>
    /// Returns a shared MAUI <see cref="ImageSource"/> backed by cached image bytes.
    /// </summary>
    /// <param name="fileName">Image file name, such as <see cref="NoPhotoFileName"/>.</param>
    /// <returns>A reusable <see cref="ImageSource"/>, or <see langword="null"/> when the asset cannot be resolved.</returns>
    public static ImageSource? GetOrCreateMauiImageSource(string fileName)
    {
        lock (CacheLock)
        {
            if (ImageSourceCache.TryGetValue(fileName, out var cached))
            {
                return cached;
            }

            var bytes = GetOrLoadPlatformImageBytesUnlocked(fileName);
            if (bytes is null)
            {
                return null;
            }

            var source = ImageSource.FromStream(() => new MemoryStream(bytes));
            ImageSourceCache[fileName] = source;
            return source;
        }
    }

    /// <summary>
    /// Preloads an image into the shared byte/bitmap/ImageSource caches and registers it with DrawnUi's image manager.
    /// </summary>
    /// <param name="fileName">Image file name, such as <see cref="NoPhotoFileName"/>.</param>
    public static void PreloadPlatformImage(string fileName)
    {
        _ = GetOrCreateMauiImageSource(fileName);
        _ = GetOrCreatePlatformImage(fileName);
        var bitmap = GetOrLoadPlatformImageBitmap(fileName);
        if (bitmap is null)
        {
            return;
        }

        SkiaImageManager.ReuseBitmaps = true;
        SkiaImageManager.Instance.AddToCache(fileName, bitmap, 3600);
    }

    /// <summary>
    /// Creates a DrawnUi avatar control backed by the preloaded shared bitmap.
    /// </summary>
    /// <param name="fileName">Image file name, such as <see cref="NoPhotoFileName"/>.</param>
    /// <param name="size">Avatar width and height in logical pixels.</param>
    /// <returns>A configured <see cref="SkiaImage"/> ready to render the cached bitmap.</returns>
    public static SkiaImage CreateAvatarImage(string fileName = NoPhotoFileName, double size = 24)
    {
        var avatar = new SkiaImage
        {
            WidthRequest = size,
            HeightRequest = size,
            VerticalOptions = LayoutOptions.Center,
            LoadSourceOnFirstDraw = false,
        };

        var image = GetOrCreatePlatformImage(fileName);
        if (image is not null)
        {
            // One shared SKImage for every avatar (one pixel copy / GPU texture instead of one per control);
            // protected so disposing an avatar does not dispose the shared image.
            avatar.SetImageInternal(image, protectFromDispose: true);
        }
        else
        {
            avatar.Source = fileName;
        }

        return avatar;
    }

    /// <summary>
    /// Returns a shared file-based MAUI <see cref="ImageSource"/>. On Android a file source resolves to the
    /// drawable resource and is set synchronously; a stream source has no cache key, so every
    /// <see cref="Image"/> decodes it again in the background.
    /// </summary>
    /// <param name="fileName">Image file name, such as <see cref="NoPhotoFileName"/>.</param>
    /// <returns>A reusable <see cref="ImageSource"/>.</returns>
    public static ImageSource GetOrCreateMauiFileImageSource(string fileName)
    {
        lock (CacheLock)
        {
            if (!FileImageSourceCache.TryGetValue(fileName, out var source))
            {
                source = ImageSource.FromFile(fileName);
                FileImageSourceCache[fileName] = source;
            }

            return source;
        }
    }

    /// <summary>
    /// Creates a MAUI <see cref="Image"/> avatar using the shared file-based <see cref="ImageSource"/>.
    /// </summary>
    /// <param name="fileName">Image file name, such as <see cref="NoPhotoFileName"/>.</param>
    /// <param name="size">Avatar width and height in logical pixels.</param>
    /// <returns>A configured <see cref="Image"/> ready to display the shared source.</returns>
    public static Image CreateMauiAvatarImage(string fileName = NoPhotoFileName, double size = 24) =>
        new()
        {
            WidthRequest = size,
            HeightRequest = size,
            VerticalOptions = LayoutOptions.Center,
            Source = GetOrCreateMauiFileImageSource(fileName),
        };

    /// <summary>
    /// Loads encoded image bytes from the app package or platform image bundle.
    /// Tries <see cref="FileSystem.OpenAppPackageFileAsync(string)"/> first, then native bundle resources.
    /// </summary>
    /// <param name="fileName">Image file name, such as <see cref="NoPhotoFileName"/>.</param>
    /// <returns>Encoded image bytes, or <see langword="null"/> when the asset cannot be resolved.</returns>
    public static byte[]? LoadPlatformImageBytes(string fileName)
    {
        var fromAppPackage = TryLoadBytesFromAppPackage(fileName);
        if (fromAppPackage is not null)
        {
            return fromAppPackage;
        }

        return LoadBytesFromPlatformBundle(fileName);
    }

    /// <summary>
    /// Loads a bitmap from the app package or platform image bundle.
    /// </summary>
    /// <param name="fileName">Image file name, such as <see cref="NoPhotoFileName"/>.</param>
    /// <returns>A decoded <see cref="SKBitmap"/>, or <see langword="null"/> when the asset cannot be resolved.</returns>
    public static SKBitmap? LoadPlatformImageBitmap(string fileName)
    {
        var bytes = LoadPlatformImageBytes(fileName);
        return bytes is null ? null : SKBitmap.Decode(bytes);
    }

    /// <summary>
    /// Must be called while already holding <see cref="CacheLock"/>.
    /// </summary>
    static byte[]? GetOrLoadPlatformImageBytesUnlocked(string fileName)
    {
        if (ByteCache.TryGetValue(fileName, out var cached))
        {
            return cached;
        }

        var bytes = LoadPlatformImageBytes(fileName);
        if (bytes is not null)
        {
            ByteCache[fileName] = bytes;
        }

        return bytes;
    }

    static byte[]? TryLoadBytesFromAppPackage(string fileName)
    {
        try
        {
            using var stream = FileSystem.OpenAppPackageFileAsync(fileName).GetAwaiter().GetResult();
            using var memoryStream = new MemoryStream();
            stream.CopyTo(memoryStream);
            return memoryStream.ToArray();
        }
        catch (Exception)
        {
            return null;
        }
    }

    static byte[]? LoadBytesFromPlatformBundle(string fileName)
    {
        var resourceName = Path.GetFileNameWithoutExtension(fileName);

#if IOS || MACCATALYST
        var uiImage = UIKit.UIImage.FromBundle(resourceName);
        if (uiImage is null)
        {
            return null;
        }

        using var data = uiImage.AsPNG();
        return data?.ToArray();
#elif ANDROID
        var context = Android.App.Application.Context;
        var resourceId = context.Resources?.GetIdentifier(resourceName, "drawable", context.PackageName) ?? 0;
        if (resourceId == 0)
        {
            return null;
        }

        using var bitmap = Android.Graphics.BitmapFactory.DecodeResource(context.Resources, resourceId);
        if (bitmap is null)
        {
            return null;
        }

        using var stream = new MemoryStream();
        bitmap.Compress(Android.Graphics.Bitmap.CompressFormat.Png!, 100, stream);
        return stream.ToArray();
#else
        return null;
#endif
    }
}
