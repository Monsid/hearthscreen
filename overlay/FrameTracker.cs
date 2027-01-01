using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

namespace Hearthscreen;

internal sealed class TrackedFrame
{
    public Rectangle Stage { get; init; }
    public string? VideoId { get; init; }
    public int Alpha { get; init; } = 100;
}

internal static class FrameTracker
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_-";

    public static TrackedFrame? Find(Bitmap bitmap)
    {
        var magentas = new List<Point>();
        var cyans = new List<Point>();
        var data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] bytes;
        int stride;
        try
        {
            stride = data.Stride;
            bytes = new byte[stride * bitmap.Height];
            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            for (var y = 0; y < bitmap.Height; y += 2)
            {
                var row = y * stride;
                for (var x = 0; x < bitmap.Width; x += 2)
                {
                    var i = row + (x * 4);
                    var b = bytes[i];
                    var g = bytes[i + 1];
                    var r = bytes[i + 2];
                    if (r > 210 && b > 210 && g < 45)
                    {
                        magentas.Add(new Point(x, y));
                    }
                    else if (g > 210 && b > 210 && r < 45)
                    {
                        cyans.Add(new Point(x, y));
                    }
                }
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        var magentaDots = Clusters(magentas);
        var cyanDots = Clusters(cyans);
        if (magentaDots.Count < 2 || cyanDots.Count < 2)
        {
            return null;
        }

        TrackedFrame? best = null;
        var bestArea = 0;
        foreach (var topLeft in magentaDots)
        {
            foreach (var bottomRight in magentaDots)
            {
                var width = bottomRight.X - topLeft.X;
                var height = bottomRight.Y - topLeft.Y;
                if (width < 280 || height < 160)
                {
                    continue;
                }

                var aspect = width / (float)height;
                if (aspect < 1.55f || aspect > 2.05f)
                {
                    continue;
                }

                var slop = Math.Max(18, width / 25);
                if (!Near(cyanDots, new Point(bottomRight.X, topLeft.Y), slop))
                {
                    continue;
                }

                if (!Near(cyanDots, new Point(topLeft.X, bottomRight.Y), slop))
                {
                    continue;
                }

                var stage = new Rectangle(
                    topLeft.X + (int)Math.Round(width * 0.012),
                    topLeft.Y + (int)Math.Round(height * 0.08),
                    Math.Max(80, (int)Math.Round(width * 0.976)),
                    Math.Max(60, (int)Math.Round(height * 0.85)));
                var area = stage.Width * stage.Height;
                if (area <= bestArea)
                {
                    continue;
                }

                bestArea = area;
                best = new TrackedFrame
                {
                    Stage = stage,
                    VideoId = ReadId(bytes, stride, bitmap.Width, bitmap.Height, topLeft, width, height),
                    Alpha = ReadAlpha(bytes, stride, bitmap.Width, bitmap.Height, topLeft, width, height),
                };
            }
        }

        return best;
    }

    private static string? ReadId(byte[] bytes, int stride, int width, int height, Point topLeft, int frameWidth, int frameHeight)
    {
        var bits = new int[66];
        var any = false;
        for (var i = 0; i < 66; i++)
        {
            var fx = 0.04 + ((i + 0.5) * 0.74 / 66.0);
            var x = topLeft.X + (int)Math.Round(frameWidth * fx);
            var y = topLeft.Y + (int)Math.Round(frameHeight * 0.965);
            var on = Bright(bytes, stride, width, height, x, y);
            bits[i] = on ? 1 : 0;
            if (on)
            {
                any = true;
            }
        }

        if (!any)
        {
            return null;
        }

        var id = new StringBuilder(11);
        for (var c = 0; c < 11; c++)
        {
            var value = 0;
            for (var b = 0; b < 6; b++)
            {
                value = (value << 1) | bits[(c * 6) + b];
            }

            if (value < 0 || value >= Alphabet.Length)
            {
                return null;
            }

            id.Append(Alphabet[value]);
        }

        var text = id.ToString();
        return text == "AAAAAAAAAAA" ? null : text;
    }

    private static int ReadAlpha(byte[] bytes, int stride, int width, int height, Point topLeft, int frameWidth, int frameHeight)
    {
        var value = 0;
        for (var i = 0; i < 7; i++)
        {
            var fx = 0.80 + ((i + 0.5) * 0.16 / 7.0);
            var x = topLeft.X + (int)Math.Round(frameWidth * fx);
            var y = topLeft.Y + (int)Math.Round(frameHeight * 0.965);
            value = (value << 1) | (Bright(bytes, stride, width, height, x, y) ? 1 : 0);
        }

        return value is >= 25 and <= 100 ? value : 100;
    }

    private static bool Bright(byte[] bytes, int stride, int width, int height, int x, int y)
    {
        var total = 0;
        var count = 0;
        for (var dy = -1; dy <= 1; dy++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                var px = x + dx;
                var py = y + dy;
                if (px < 0 || py < 0 || px >= width || py >= height)
                {
                    continue;
                }

                var i = (py * stride) + (px * 4);
                total += bytes[i] + bytes[i + 1] + bytes[i + 2];
                count++;
            }
        }

        return count > 0 && (total / count) > 280;
    }

    private static List<Point> Clusters(List<Point> points)
    {
        var groups = new List<List<Point>>();
        foreach (var point in points)
        {
            List<Point>? group = null;
            foreach (var candidate in groups)
            {
                var anchor = candidate[0];
                var dx = point.X - anchor.X;
                var dy = point.Y - anchor.Y;
                if ((dx * dx) + (dy * dy) <= 36 * 36)
                {
                    group = candidate;
                    break;
                }
            }

            if (group == null)
            {
                group = new List<Point>();
                groups.Add(group);
            }

            group.Add(point);
        }

        var centers = new List<Point>();
        foreach (var group in groups)
        {
            if (group.Count < 2)
            {
                continue;
            }

            var minX = group.Min(p => p.X);
            var maxX = group.Max(p => p.X);
            var minY = group.Min(p => p.Y);
            var maxY = group.Max(p => p.Y);
            if (maxX - minX > 64 || maxY - minY > 64)
            {
                continue;
            }

            centers.Add(new Point((int)group.Average(p => p.X), (int)group.Average(p => p.Y)));
        }

        return centers;
    }

    private static bool Near(List<Point> points, Point target, int slop)
    {
        var limit = slop * slop;
        foreach (var point in points)
        {
            var dx = point.X - target.X;
            var dy = point.Y - target.Y;
            if ((dx * dx) + (dy * dy) <= limit)
            {
                return true;
            }
        }

        return false;
    }
}
