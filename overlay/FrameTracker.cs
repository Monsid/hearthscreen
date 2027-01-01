using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Hearthscreen;

internal static class FrameTracker
{
    private const float DesignWidth = 480f;
    private const float DesignHeight = 320f;

    public static Rectangle? FindStage(Bitmap bitmap)
    {
        var magentas = new List<Point>();
        var cyans = new List<Point>();
        var data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var stride = data.Stride;
            var bytes = new byte[stride * bitmap.Height];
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

        Rectangle? best = null;
        var bestArea = 0;
        foreach (var topLeft in magentaDots)
        {
            foreach (var bottomRight in magentaDots)
            {
                var width = bottomRight.X - topLeft.X;
                var height = bottomRight.Y - topLeft.Y;
                if (width < 140 || height < 90)
                {
                    continue;
                }

                var aspect = width / (float)height;
                if (aspect < 1.25f || aspect > 1.8f)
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

                var scaleX = width / DesignWidth;
                var scaleY = height / DesignHeight;
                var stage = new Rectangle(
                    topLeft.X + (int)Math.Round(10f * scaleX),
                    topLeft.Y + (int)Math.Round(38f * scaleY),
                    Math.Max(80, (int)Math.Round(460f * scaleX)),
                    Math.Max(60, (int)Math.Round(218f * scaleY)));
                var area = stage.Width * stage.Height;
                if (area > bestArea)
                {
                    bestArea = area;
                    best = stage;
                }
            }
        }

        return best;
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
