using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

namespace Hearthscreen;

internal readonly struct MarkerSignal
{
    public bool Open { get; init; }
    public int Place { get; init; }
}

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
                for (var x = 0; x < bitmap.Width; x++)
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

        var rows = new Dictionary<int, List<Point>>();
        foreach (var point in reds)
        {
            var key = point.Y / 6;
            if (!rows.TryGetValue(key, out var points))
            {
                points = new List<Point>();
                rows[key] = points;
            }

            points.Add(point);
        }

        TrackedFrame? best = null;
        var bestScore = 0;
        foreach (var pair in rows)
        {
            var xs = new List<int>(pair.Value.Count);
            foreach (var point in pair.Value)
            {
                xs.Add(point.X);
            }

            var ticks = RegularTicks(xs);
            if (ticks == null)
            {
                continue;
            }

            var y = TickRow(pair.Value, ticks[0], ticks[^1]);
            var bits = new int[TotalBits];
            for (var i = 0; i < TotalBits; i++)
            {
                var x = (ticks[i] + ticks[i + 1]) / 2;
                bits[i] = Bright(bytes, stride, bitmap.Width, bitmap.Height, x, y) ? 1 : 0;
            }

            if (!TryMeasureFrame(bytes, stride, bitmap.Width, bitmap.Height, ticks, y, out var frameLeft, out var top, out var frameWidth, out var frameHeight))
            {
                var looseId = DecodeId(bits);
                if (looseId != null && best == null)
                {
                    best = new TrackedFrame
                    {
                        Stage = new Rectangle(0, 0, 1, 1),
                        VideoId = looseId,
                        Alpha = DecodeAlpha(bits),
                    };
                }

                continue;
            }

            var stage = FitVideo(frameLeft, top, frameWidth, frameHeight);
            stage = ClampInside(stage, frameLeft, top, frameWidth, frameHeight);
            if (stage.Width < 80 || stage.Height < 48)
            {
                continue;
            }

            if (stage.Width * stage.Height <= bestScore)
            {
                continue;
            }

            bestScore = stage.Width * stage.Height;
            best = new TrackedFrame
            {
                Stage = stage,
                VideoId = DecodeId(bits),
                Alpha = DecodeAlpha(bits),
            };
        }

        return best;
    }

    private static int[]? RegularTicks(List<int> xs)
    {
        if (xs.Count < TotalBits)
        {
            return null;
        }

        xs.Sort();
        var blobs = new List<int>();
        var sum = 0;
        var count = 0;
        var anchor = xs[0];
        foreach (var x in xs)
        {
            if (count > 0 && x - anchor > 2)
            {
                blobs.Add(sum / count);
                sum = 0;
                count = 0;
            }

            sum += x;
            count++;
            anchor = x;
        }

        if (count > 0)
        {
            blobs.Add(sum / count);
        }

        var need = TotalBits + 1;
        if (blobs.Count < need)
        {
            return null;
        }

        if (blobs.Count == need)
        {
            return Even(blobs, 0, need) ? blobs.ToArray() : null;
        }

        int[]? best = null;
        var bestError = double.MaxValue;
        for (var start = 0; start <= blobs.Count - need; start++)
        {
            if (!Even(blobs, start, need))
            {
                continue;
            }

            var pitch = (blobs[start + need - 1] - blobs[start]) / (double)TotalBits;
            var error = 0.0;
            for (var i = 1; i < need; i++)
            {
                error += Math.Abs(blobs[start + i] - blobs[start] - (pitch * i));
            }

            if (error < bestError)
            {
                bestError = error;
                best = blobs.GetRange(start, need).ToArray();
            }
        }

        return best;
    }

    private static bool Even(List<int> blobs, int start, int count)
    {
        var pitch = (blobs[start + count - 1] - blobs[start]) / (double)(count - 1);
        if (pitch < 3)
        {
            return false;
        }

        for (var i = 1; i < count; i++)
        {
            var expected = blobs[start] + (pitch * i);
            if (Math.Abs(blobs[start + i] - expected) > Math.Max(2, pitch * 0.35))
            {
                return false;
            }
        }

        return true;
    }

    private static Rectangle FitVideo(int frameLeft, int frameTop, int frameWidth, int frameHeight)
    {
        var titleH = Math.Max(46, (int)Math.Round(frameHeight * 0.14));
        var codeH = Math.Max(36, (int)Math.Round(frameHeight * 0.10));
        var boxX = frameLeft + (int)Math.Round(frameWidth * 0.02);
        var boxY = frameTop + titleH + 6;
        var boxW = Math.Max(80, (int)Math.Round(frameWidth * 0.96));
        var boxH = Math.Max(60, frameHeight - titleH - codeH - 12);
        var vidW = boxW;
        var vidH = (int)Math.Round(vidW * 9.0 / 16.0);
        if (vidH > boxH)
        {
            vidH = boxH;
            vidW = (int)Math.Round(vidH * 16.0 / 9.0);
        }

        var x = boxX + ((boxW - vidW) / 2);
        var y = boxY + ((boxH - vidH) / 2);
        var bottom = frameTop + frameHeight - codeH;
        if (y < boxY)
        {
            y = boxY;
        }

        if (y + vidH > bottom)
        {
            vidH = Math.Max(48, bottom - y);
            vidW = (int)Math.Round(vidH * 16.0 / 9.0);
            x = boxX + ((boxW - vidW) / 2);
        }

        return new Rectangle(x, y, Math.Max(1, vidW), Math.Max(1, vidH));
    }

    private static Rectangle ClampInside(Rectangle stage, int frameLeft, int frameTop, int frameWidth, int frameHeight)
    {
        var titleH = Math.Max(46, (int)Math.Round(frameHeight * 0.14));
        var codeH = Math.Max(36, (int)Math.Round(frameHeight * 0.10));
        var left = frameLeft + 2;
        var top = frameTop + titleH;
        var right = frameLeft + frameWidth - 2;
        var bottom = frameTop + frameHeight - codeH;
        var x = Math.Max(stage.X, left);
        var y = Math.Max(stage.Y, top);
        var farX = Math.Min(stage.Right, right);
        var farY = Math.Min(stage.Bottom, bottom);
        if (farY - y < 48)
        {
            y = top;
            farY = Math.Max(top + 48, bottom);
        }

        if (farX - x < 80)
        {
            x = left;
            farX = Math.Max(left + 80, right);
        }

        var width = farX - x;
        var height = farY - y;
        var fitW = width;
        var fitH = (int)Math.Round(fitW * 9.0 / 16.0);
        if (fitH > height)
        {
            fitH = height;
            fitW = (int)Math.Round(fitH * 16.0 / 9.0);
        }

        var placeX = x + ((width - fitW) / 2);
        var placeY = y + ((height - fitH) / 2);
        if (placeY < top)
        {
            placeY = top;
        }

        return new Rectangle(placeX, placeY, Math.Max(1, fitW), Math.Max(1, fitH));
    }

    public static MarkerSignal? ReadMarker(Bitmap bitmap)
    {
        var data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] bytes;
        int stride;
        try
        {
            stride = data.Stride;
            bytes = new byte[stride * bitmap.Height];
            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        var rows = new Dictionary<int, List<Point>>();
        for (var y = 0; y < bitmap.Height; y++)
        {
            var row = y * stride;
            List<Point>? marks = null;
            for (var x = 0; x < bitmap.Width; x++)
            {
                var i = row + (x * 4);
                var kind = Hue(bytes[i + 2], bytes[i + 1], bytes[i]);
                if (kind == 0)
                {
                    continue;
                }

                marks ??= new List<Point>();
                marks.Add(new Point(x, kind));
            }

            if (marks != null && marks.Count >= 8)
            {
                rows[y] = marks;
            }
        }

        foreach (var pair in rows)
        {
            var signal = MatchRow(bytes, stride, bitmap.Width, bitmap.Height, pair.Key, pair.Value);
            if (signal != null)
            {
                return signal;
            }
        }

        return null;
    }

    private static MarkerSignal? MatchRow(byte[] bytes, int stride, int width, int height, int y, List<Point> points)
    {
        var blobs = new List<Point>();
        var start = points[0].X;
        var kind = points[0].Y;
        var last = points[0].X;
        var count = 1;
        for (var i = 1; i < points.Count; i++)
        {
            var point = points[i];
            if (point.X - last <= 2 && point.Y == kind)
            {
                last = point.X;
                count++;
                continue;
            }

            if (count >= 2)
            {
                blobs.Add(new Point((start + last) / 2, kind));
            }

            start = point.X;
            last = point.X;
            kind = point.Y;
            count = 1;
        }

        if (count >= 2)
        {
            blobs.Add(new Point((start + last) / 2, kind));
        }

        for (var i = 0; i + 5 < blobs.Count; i++)
        {
            if (blobs[i].Y != 1 || blobs[i + 1].Y != 2 || blobs[i + 2].Y != 1
                || blobs[i + 3].Y != 2 || blobs[i + 4].Y != 1 || blobs[i + 5].Y != 2)
            {
                continue;
            }

            var min = int.MaxValue;
            var max = 0;
            for (var g = 0; g < 5; g++)
            {
                var gap = blobs[i + g + 1].X - blobs[i + g].X;
                if (gap < min)
                {
                    min = gap;
                }

                if (gap > max)
                {
                    max = gap;
                }
            }

            if (min < 3 || max > min * 3)
            {
                continue;
            }

            var sampleX = blobs[i + 5].X + min;
            var white = 0;
            var dark = 0;
            for (var x = sampleX - 2; x <= sampleX + 2 && x < width; x++)
            {
                if (x < 0)
                {
                    continue;
                }
                for (var yy = Math.Max(0, y - 1); yy <= Math.Min(height - 1, y + 1); yy++)
                {
                    var p = (yy * stride) + (x * 4);
                    var r = bytes[p + 2];
                    var g = bytes[p + 1];
                    var b = bytes[p];
                    if (r > 210 && g > 210 && b > 210)
                    {
                        white++;
                    }
                    else if (r < 45 && g < 45 && b < 45)
                    {
                        dark++;
                    }
                }
            }

            bool? open = null;
            if (white >= 4 && white > dark)
            {
                open = true;
            }
            else if (dark >= 4 && dark > white)
            {
                open = false;
            }

            if (open == null)
            {
                continue;
            }

            var place = 0;
            var uiX = blobs[i].X - min;
            var green = 0;
            var blue = 0;
            for (var x = uiX - 2; x <= uiX + 2 && x < width; x++)
            {
                if (x < 0)
                {
                    continue;
                }

                for (var yy = Math.Max(0, y - 1); yy <= Math.Min(height - 1, y + 1); yy++)
                {
                    var p = (yy * stride) + (x * 4);
                    var r = bytes[p + 2];
                    var g = bytes[p + 1];
                    var b = bytes[p];
                    if (r < 70 && g > 180 && b < 70)
                    {
                        green++;
                    }
                    else if (r < 70 && g < 70 && b > 180)
                    {
                        blue++;
                    }
                }
            }

            if (blue >= 3 && blue > green)
            {
                place = 2;
            }
            else if (green >= 3 && green > blue)
            {
                place = 1;
            }

            return new MarkerSignal { Open = open.Value, Place = place };
        }

        return null;
    }

    private static int Hue(byte r, byte g, byte b)
    {
        if (r > 200 && g < 70 && b < 70)
        {
            return 1;
        }

        if (r < 70 && g > 200 && b > 200)
        {
            return 2;
        }

        return 0;
    }

    private static int TickRow(List<Point> points, int left, int right)
    {
        var ys = new List<int>();
        foreach (var point in points)
        {
            if (point.X >= left - 4 && point.X <= right + 4)
            {
                ys.Add(point.Y);
            }
        }

        if (ys.Count == 0)
        {
            return points[0].Y;
        }

        ys.Sort();
        return ys[ys.Count / 2];
    }

    private static bool TryMeasureFrame(byte[] bytes, int stride, int bitmapWidth, int bitmapHeight, int[] ticks, int tickY, out int frameLeft, out int frameTop, out int frameWidth, out int frameHeight)
    {
        frameLeft = 0;
        frameTop = 0;
        frameWidth = 0;
        frameHeight = 0;
        var span = ticks[^1] - ticks[0];
        frameWidth = (int)Math.Round(span / 0.92);
        frameLeft = ticks[0] - (int)Math.Round(frameWidth * 0.04);
        if (frameWidth < 200)
        {
            return false;
        }

        var bottom = -1;
        var seen = false;
        for (var y = tickY + 2; y < Math.Min(bitmapHeight, tickY + 96); y++)
        {
            if (IsGoldLine(bytes, stride, bitmapWidth, y, frameLeft, frameLeft + frameWidth))
            {
                bottom = y;
                seen = true;
            }
            else if (seen)
            {
                break;
            }
        }

        if (bottom < 0)
        {
            return false;
        }

        var gap = bottom - tickY;
        if (gap < 3)
        {
            return false;
        }

        var predictedTop = (int)Math.Round(bottom - (gap / 0.035));
        var band = Math.Max(14, gap);
        var matched = -1;
        for (var y = Math.Max(0, predictedTop - band); y <= predictedTop + band && y < tickY - 20; y++)
        {
            if (!IsGoldLine(bytes, stride, bitmapWidth, y, frameLeft, frameLeft + frameWidth))
            {
                continue;
            }

            if (matched < 0 || Math.Abs(y - predictedTop) < Math.Abs(matched - predictedTop))
            {
                matched = y;
            }
        }

        if (matched < 0)
        {
            frameTop = Math.Max(0, predictedTop);
        }
        else
        {
            var outer = matched;
            for (var y = matched; y >= Math.Max(0, matched - 12); y--)
            {
                if (IsGoldLine(bytes, stride, bitmapWidth, y, frameLeft, frameLeft + frameWidth))
                {
                    outer = y;
                }
            }

            frameTop = outer;
        }

        frameHeight = bottom - frameTop;
        return frameHeight >= 120 && frameTop >= 0 && frameTop < tickY - 30;
    }

    private static bool IsGoldLine(byte[] bytes, int stride, int bitmapWidth, int y, int left, int right)
    {
        if (y < 0 || y * stride >= bytes.Length)
        {
            return false;
        }

        var start = Math.Max(0, left);
        var end = Math.Min(bitmapWidth - 1, right);
        if (end - start < 80)
        {
            return false;
        }

        var hits = 0;
        var min = int.MaxValue;
        var max = -1;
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

        var span = end - start;
        return hits > span / 18 && min - left < 28 && right - max < 28;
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

    public static bool IsEditing(Bitmap bitmap)
    {
        var data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var stride = data.Stride;
            var bytes = new byte[stride * bitmap.Height];
            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            var buckets = new Dictionary<int, int>();
            for (var y = 0; y < bitmap.Height; y += 2)
            {
                var row = y * stride;
                for (var x = 0; x < bitmap.Width; x += 2)
                {
                    var i = row + (x * 4);
                    var b = bytes[i];
                    var g = bytes[i + 1];
                    var r = bytes[i + 2];
                    if (r > 210 && g < 40 && b > 210)
                    {
                        var key = ((y / 24) << 16) | (x / 24);
                        buckets.TryGetValue(key, out var count);
                        count++;
                        buckets[key] = count;
                        if (count >= 8)
                        {
                            return true;
                        }
                    }
                }
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        return false;
    }
}
