using SkiaSharp;

namespace Promoria.Services;

/// <summary>Finds the most eye-catching color of an image, to use as the video's main color.</summary>
public static class ColorExtractor
{
    private const int SampleSize = 48;
    private const int HueBuckets = 12;

    /// <summary>The color as "#RRGGBB", or null when the image has no clear color (gray, black, white).</summary>
    public static string? FromImage(string path)
    {
        try
        {
            using var original = SKBitmap.Decode(path);
            if (original is null)
                return null;

            using var small = original.Resize(new SKImageInfo(SampleSize, SampleSize), SKFilterQuality.Medium);
            if (small is null)
                return null;

            var weights = new float[HueBuckets];
            var sums = new (float R, float G, float B)[HueBuckets];

            for (var y = 0; y < small.Height; y++)
            {
                for (var x = 0; x < small.Width; x++)
                {
                    var color = small.GetPixel(x, y);
                    if (color.Alpha < 128)
                        continue;

                    color.ToHsv(out var hue, out var saturation, out var value);
                    if (saturation < 25 || value < 25)
                        continue;

                    // Vivid, bright pixels count most.
                    var weight = saturation / 100f * (value / 100f);
                    var bucket = (int)(hue / 360f * HueBuckets) % HueBuckets;
                    weights[bucket] += weight;
                    sums[bucket].R += color.Red * weight;
                    sums[bucket].G += color.Green * weight;
                    sums[bucket].B += color.Blue * weight;
                }
            }

            var best = Array.IndexOf(weights, weights.Max());
            if (weights[best] < 1)
                return null;

            var w = weights[best];
            return $"#{(byte)(sums[best].R / w):X2}{(byte)(sums[best].G / w):X2}{(byte)(sums[best].B / w):X2}";
        }
        catch
        {
            return null;
        }
    }
}
