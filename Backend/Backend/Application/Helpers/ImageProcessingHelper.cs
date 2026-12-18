using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Formats;

namespace Backend.Application.Helpers;

public static class ImageProcessingHelper
{
    public const string SupportedFormatsMessage =
        "Поддерживаются только изображения JPEG, PNG и WebP";

    public static string? DetectContentType(byte[] content)
    {
        if (content.Length >= 3 &&
            content[0] == 0xFF && content[1] == 0xD8 && content[2] == 0xFF)
        {
            return "image/jpeg";
        }

        if (content.Length >= 8 &&
            content[0] == 0x89 && content[1] == 0x50 && content[2] == 0x4E && content[3] == 0x47 &&
            content[4] == 0x0D && content[5] == 0x0A && content[6] == 0x1A && content[7] == 0x0A)
        {
            return "image/png";
        }

        if (content.Length >= 12 &&
            content[0] == 0x52 && content[1] == 0x49 && content[2] == 0x46 && content[3] == 0x46 &&
            content[8] == 0x57 && content[9] == 0x45 && content[10] == 0x42 && content[11] == 0x50)
        {
            return "image/webp";
        }

        return null;
    }

    public static byte[]? Reencode(
        byte[] content,
        string contentType,
        int maxSourceDimension,
        int maxWidth,
        int maxHeight,
        uint? maxFrames = null)
    {
        try
        {
            // Размеры читаются из заголовка без декодирования пикселей.
            var info = Image.Identify(content);
            if (info.Width < 1 || info.Height < 1 ||
                info.Width > maxSourceDimension || info.Height > maxSourceDimension)
            {
                return null;
            }

            using var image = maxFrames is { } limit
                ? Image.Load(new DecoderOptions { MaxFrames = limit }, content)
                : Image.Load(content);

            // Учитываем EXIF-ориентацию до удаления метаданных.
            image.Mutate(context =>
            {
                context.AutoOrient();

                if (image.Width > maxWidth || image.Height > maxHeight)
                {
                    context.Resize(new ResizeOptions
                    {
                        Size = new Size(maxWidth, maxHeight),
                        Mode = ResizeMode.Max
                    });
                }
            });

            image.Metadata.ExifProfile = null;
            image.Metadata.IccProfile = null;
            image.Metadata.IptcProfile = null;
            image.Metadata.XmpProfile = null;
            image.Metadata.GetPngMetadata().TextData.Clear();

            using var output = new MemoryStream();

            switch (contentType)
            {
                case "image/jpeg":
                    image.SaveAsJpeg(output);
                    break;
                case "image/png":
                    image.SaveAsPng(output);
                    break;
                case "image/webp":
                    image.SaveAsWebp(output);
                    break;
                default:
                    return null;
            }

            return output.ToArray();
        }
        catch (Exception ex) when (ex is ImageFormatException or NotSupportedException or InvalidOperationException)
        {
            return null;
        }
    }
}
