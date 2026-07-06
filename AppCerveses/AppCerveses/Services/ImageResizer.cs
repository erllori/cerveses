using Microsoft.Maui.Graphics;
using Microsoft.Maui.Graphics.Platform;

namespace AppCerveses.Services;

/// <summary>Redueix imatges a un costat màxim i re-codifica a JPEG.</summary>
public static class ImageResizer
{
    public static byte[] ToJpeg(byte[] data, int maxSide = 1000, float quality = 0.8f)
    {
        using var input = new MemoryStream(data);
        var image = PlatformImage.FromStream(input);
        var scale = Math.Min(1f, maxSide / Math.Max(image.Width, image.Height));
        using var resized = scale < 1f
            ? image.Resize(image.Width * scale, image.Height * scale, ResizeMode.Fit, true)
            : image;
        using var output = new MemoryStream();
        resized.Save(output, ImageFormat.Jpeg, quality);
        return output.ToArray();
    }
}
