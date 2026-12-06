using SkiaSharp;

namespace ImageClassifier.Core;

public static class ImageFeatures
{
    public const int Side = 28;
    public const int Count = Side * Side;

    private const long MaxFileSize = 20 * 1024 * 1024;
    private const long MaxPixelCount = 16_000_000;

    public static SKBitmap Read(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length > MaxFileSize)
        {
            throw new InvalidDataException("Görselin boyutu 20 MB sınırını aşıyor.");
        }

        using var codec = SKCodec.Create(stream)
            ?? throw new InvalidDataException("Dosya okunabilir bir görsel içermiyor.");
        if ((long)codec.Info.Width * codec.Info.Height > MaxPixelCount)
        {
            throw new InvalidDataException("Görselin çözünürlüğü 16 megapiksel sınırını aşıyor.");
        }

        var bitmap = new SKBitmap(codec.Info.Width, codec.Info.Height);
        if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) == SKCodecResult.Success)
        {
            return bitmap;
        }

        bitmap.Dispose();
        throw new InvalidDataException("Görsel eksik veya bozuk.");
    }

    public static float[] Extract(SKBitmap image)
    {
        double scale = (double)Side / Math.Max(image.Width, image.Height);
        int width = Math.Max(1, (int)Math.Round(image.Width * scale));
        int height = Math.Max(1, (int)Math.Round(image.Height * scale));
        int left = (Side - width) / 2;
        int top = (Side - height) / 2;

        using var resized = image.Resize(new SKImageInfo(width, height),
            new SKSamplingOptions(SKFilterMode.Linear))
            ?? throw new InvalidDataException("Görsel ölçeklenemedi.");

        var features = new float[Count];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var color = resized.GetPixel(x, y);
                float luminance = 0.2126f * color.Red + 0.7152f * color.Green + 0.0722f * color.Blue;
                features[(top + y) * Side + left + x] = luminance * color.Alpha / (255f * 255f);
            }
        }

        return features;
    }
}
