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
    private const int IdBits = 66;
    private const int AlphaBits = 7;
    private const int TotalBits = IdBits + AlphaBits;

    public static TrackedFrame? Find(Bitmap bitmap)
    {
        var data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] bytes;
        int stride;
        var reds = new List<Point>();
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
                    if (r > 190 && g < 70 && b < 70)
                    {
                        reds.Add(new Point(x, y));
                    }
                }
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        if (reds.Count < TotalBits)
        {
            return null;
        }

        var rows = new Dictionary<int, List<int>>();
        foreach (var point in reds)
        {
            var key = point.Y / 6;
            if (!rows.TryGetValue(key, out var xs))
            {
                xs = new List<int>();
                rows[key] = xs;
            }

            xs.Add(point.X);
        }

        TrackedFrame? best = null;
        var bestScore = 0;
        foreach (var pair in rows)
        {
            var ticks = Ticks(pair.Value);
            if (ticks.Count != TotalBits + 1)
            {
                continue;
            }

            var pitch = (ticks[^1] - ticks[0]) / (double)TotalBits;
            if (pitch < 4)
            {
                continue;
            }

            var regular = true;
            for (var i = 1; i < ticks.Count; i++)
            {
                var expected = ticks[0] + (pitch * i);
                if (Math.Abs(ticks[i] - expected) > pitch * 0.45)
                {
                    regular = false;
                    break;
                }
            }

            if (!regular)
            {
                continue;
            }

            var y = (pair.Key * 6) + 2;
            var bits = new int[TotalBits];
            for (var i = 0; i < TotalBits; i++)
            {
                var x = (int)Math.Round((ticks[i] + ticks[i + 1]) / 2.0);
                bits[i] = Bright(bytes, stride, bitmap.Width, bitmap.Height, x, y) ? 1 : 0;
            }

            var id = DecodeId(bits);
            if (id == null)
            {
                continue;
            }

            var frameWidth = (int)Math.Round((ticks[^1] - ticks[0]) / 0.92);
            var frameLeft = ticks[0] - (int)Math.Round(frameWidth * 0.04);
            var top = FindTop(bytes, stride, bitmap.Width, frameLeft, frameLeft + frameWidth, y);
            var height = top >= 0
                ? (int)Math.Round((y - top) / 0.965)
                : (int)Math.Round(frameWidth * 9.0 / 16.0);
            if (top < 0)
            {
                top = Math.Max(0, y - (int)Math.Round(height * 0.965));
            }

            if (frameWidth < 300 || height < 160)
            {
                continue;
            }

            var stage = new Rectangle(
                frameLeft + (int)Math.Round(frameWidth * 0.012),
                top + (int)Math.Round(height * 0.08),
                Math.Max(80, (int)Math.Round(frameWidth * 0.976)),
                Math.Max(60, (int)Math.Round(height * 0.85)));
            if (stage.Width * stage.Height <= bestScore)
            {
                continue;
            }

            bestScore = stage.Width * stage.Height;
            best = new TrackedFrame
            {
                Stage = stage,
                VideoId = id,
                Alpha = DecodeAlpha(bits),
            };
        }

        return best;
    }

    private static List<int> Ticks(List<int> xs)
    {
        xs.Sort();
        var ticks = new List<int>();
        var sum = 0;
        var count = 0;
        var anchor = xs[0];
        foreach (var x in xs)
        {
            if (count > 0 && x - anchor > 8)
            {
                ticks.Add(sum / count);
                sum = 0;
                count = 0;
            }

            sum += x;
            count++;
            anchor = x;
        }

        if (count > 0)
        {
            ticks.Add(sum / count);
        }

        return ticks;
    }

    private static string? DecodeId(int[] bits)
    {
        var any = false;
        var id = new StringBuilder(11);
        for (var c = 0; c < 11; c++)
        {
            var value = 0;
            for (var b = 0; b < 6; b++)
            {
                var bit = bits[(c * 6) + b];
                value = (value << 1) | bit;
                if (bit == 1)
                {
                    any = true;
                }
            }

            if (value < 0 || value >= Alphabet.Length)
            {
                return null;
            }

            id.Append(Alphabet[value]);
        }

        if (!any)
        {
            return null;
        }

        var text = id.ToString();
        return text == "AAAAAAAAAAA" ? null : text;
    }

    private static int DecodeAlpha(int[] bits)
    {
        var value = 0;
        for (var i = 0; i < AlphaBits; i++)
        {
            value = (value << 1) | bits[IdBits + i];
        }

        return value is >= 25 and <= 100 ? value : 100;
    }

    private static int FindTop(byte[] bytes, int stride, int width, int left, int right, int above)
    {
        var found = -1;
        for (var y = 0; y < above - 80; y += 2)
        {
            var hits = 0;
            var min = int.MaxValue;
            var max = -1;
            var start = Math.Max(0, left - 8);
            var end = Math.Min(width - 1, right + 8);
            var row = y * stride;
            for (var x = start; x <= end; x += 2)
            {
                var i = row + (x * 4);
                var b = bytes[i];
                var g = bytes[i + 1];
                var r = bytes[i + 2];
                if (r > 150 && g > 80 && b < 160 && r > g && r - b > 40)
                {
                    hits++;
                    if (x < min)
                    {
                        min = x;
                    }

                    if (x > max)
                    {
                        max = x;
                    }
                }
            }

            if (hits > 12 && Math.Abs(min - left) < 36 && Math.Abs(max - right) < 36)
            {
                found = y;
                break;
            }
        }

        return found;
    }

    private static bool Bright(byte[] bytes, int stride, int width, int height, int x, int y)
    {
        var total = 0;
        var count = 0;
        for (var dy = -2; dy <= 2; dy++)
        {
            var py = y + dy;
            if (py < 0 || py >= height || x < 0 || x >= width)
            {
                continue;
            }

            var i = (py * stride) + (x * 4);
            total += bytes[i] + bytes[i + 1] + bytes[i + 2];
            count++;
        }

        return count > 0 && (total / count) > 280;
    }
}
