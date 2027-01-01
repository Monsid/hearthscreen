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
        var data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] bytes;
        int stride;
        var gold = new List<Edge>();
        var codes = new List<Edge>();
        try
        {
            stride = data.Stride;
            bytes = new byte[stride * bitmap.Height];
            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            for (var y = 0; y < bitmap.Height; y += 2)
            {
                var row = y * stride;
                var goldLeft = -1;
                var goldRight = -1;
                var goldCount = 0;
                var codeLeft = -1;
                var codeRight = -1;
                var white = 0;
                var black = 0;
                var changes = 0;
                var have = false;
                var prevWhite = false;
                for (var x = 0; x < bitmap.Width; x += 2)
                {
                    var i = row + (x * 4);
                    var b = bytes[i];
                    var g = bytes[i + 1];
                    var r = bytes[i + 2];
                    if (r > 150 && g > 80 && b < 160 && r > g && g + 15 > b && r - b > 40)
                    {
                        if (goldLeft < 0)
                        {
                            goldLeft = x;
                        }

                        goldRight = x;
                        goldCount++;
                    }

                    var lum = r + g + b;
                    var isWhite = lum > 520;
                    var isBlack = lum < 70;
                    if (!isWhite && !isBlack)
                    {
                        continue;
                    }

                    if (codeLeft < 0)
                    {
                        codeLeft = x;
                    }

                    codeRight = x;
                    if (isWhite)
                    {
                        white++;
                    }
                    else
                    {
                        black++;
                    }

                    if (have && isWhite != prevWhite)
                    {
                        changes++;
                    }

                    prevWhite = isWhite;
                    have = true;
                }

                if (goldLeft >= 0 && goldRight - goldLeft > 340 && goldCount > (goldRight - goldLeft) / 8)
                {
                    gold.Add(new Edge(goldLeft, y, goldRight));
                }

                if (changes >= 8 && white >= 12 && black >= 8 && codeRight - codeLeft > 300)
                {
                    codes.Add(new Edge(codeLeft, y, codeRight));
                }
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        TrackedFrame? best = null;
        var bestArea = 0;
        foreach (var code in codes)
        {
            Edge? bottom = null;
            Edge? top = null;
            foreach (var edge in gold)
            {
                if (Math.Abs(edge.Right - code.Right) > 80 && edge.Right < code.Right)
                {
                    continue;
                }

                if (edge.Y >= code.Y - 8 && edge.Y <= code.Y + 48)
                {
                    if (bottom == null || edge.Y > bottom.Value.Y)
                    {
                        bottom = edge;
                    }
                }
            }

            if (bottom == null)
            {
                continue;
            }

            foreach (var edge in gold)
            {
                if (edge.Y > code.Y - 120)
                {
                    continue;
                }

                if (Math.Abs(edge.Left - bottom.Value.Left) > 48 || Math.Abs(edge.Right - bottom.Value.Right) > 48)
                {
                    continue;
                }

                if (top == null || edge.Y < top.Value.Y)
                {
                    top = edge;
                }
            }

            if (top == null)
            {
                continue;
            }

            var width = bottom.Value.Right - top.Value.Left;
            var height = bottom.Value.Y - top.Value.Y;
            if (width < 300 || height < 160)
            {
                continue;
            }

            var stage = new Rectangle(
                top.Value.Left + (int)Math.Round(width * 0.012),
                top.Value.Y + (int)Math.Round(height * 0.08),
                Math.Max(80, (int)Math.Round(width * 0.976)),
                Math.Max(60, (int)Math.Round(height * 0.85)));
            var area = stage.Width * stage.Height;
            if (area <= bestArea)
            {
                continue;
            }

            bestArea = area;
            var origin = new Point(top.Value.Left, top.Value.Y);
            best = new TrackedFrame
            {
                Stage = stage,
                VideoId = ReadId(bytes, stride, bitmap.Width, bitmap.Height, origin, width, height),
                Alpha = ReadAlpha(bytes, stride, bitmap.Width, bitmap.Height, origin, width, height),
            };
        }

        return best;
    }

    private readonly record struct Edge(int Left, int Y, int Right);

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
}
