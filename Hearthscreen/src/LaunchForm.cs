using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Hearthscreen;

internal sealed class LaunchForm : Form
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 30 };
    private readonly long _started = Environment.TickCount64;
    private bool _ready;
    private bool _instruction;
    private float _progress;
    private float _flame;

    public LaunchForm(OverlayForm overlay)
    {
        Text = "Hearthscreen";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = false;
        TopMost = true;
        BackColor = Color.FromArgb(14, 10, 8);
        ClientSize = new Size(760, 460);
        DoubleBuffered = true;
        KeyPreview = true;
        overlay.VideoReady += (_, _) => _ready = true;
        _timer.Tick += (_, _) => Advance();
        _timer.Start();
        MouseDown += (_, _) =>
        {
            if (_instruction)
            {
                Close();
            }
        };
        KeyDown += (_, e) =>
        {
            if (_instruction && e.KeyCode is Keys.Enter or Keys.Escape or Keys.Space)
            {
                Close();
            }
        };
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        BringToFront();
    }

    private void Advance()
    {
        _flame += 0.18f;
        var elapsed = Environment.TickCount64 - _started;
        var crawl = Math.Min(92f, elapsed / 26f);
        if ((_ready && elapsed > 1400) || elapsed > 7000)
        {
            crawl = 100f;
        }

        _progress += Math.Max(0.8f, (crawl - _progress) * 0.18f);
        if (_progress > crawl)
        {
            _progress = crawl;
        }

        if (_progress >= 99.5f)
        {
            _progress = 100f;
            _instruction = true;
        }

        if (_instruction)
        {
            TopMost = true;
        }

        if (IsHandleCreated)
        {
            WowWindow.SetWindowPos(Handle, WowWindow.HwndTopmost, 0, 0, 0, 0, WowWindow.SwpNoMove | WowWindow.SwpNoSize | WowWindow.SwpNoActivate);
        }

        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        var bounds = ClientRectangle;
        using (var sky = new LinearGradientBrush(bounds, Color.FromArgb(28, 16, 12), Color.FromArgb(8, 6, 10), 90f))
        {
            g.FillRectangle(sky, bounds);
        }

        using (var glow = new SolidBrush(Color.FromArgb(38, 120, 48, 12)))
        {
            g.FillEllipse(glow, 180, 20, 400, 280);
        }

        using var gold = new Pen(Color.FromArgb(214, 168, 72), 2f);
        using var dim = new Pen(Color.FromArgb(120, 168, 116, 48), 1f);
        g.DrawRectangle(gold, 18, 18, Width - 37, Height - 37);
        g.DrawRectangle(dim, 26, 26, Width - 53, Height - 53);
        DrawCorner(g, 18, 18, 1, 1);
        DrawCorner(g, Width - 19, 18, -1, 1);
        DrawCorner(g, 18, Height - 19, 1, -1);
        DrawCorner(g, Width - 19, Height - 19, -1, -1);

        var cx = Width / 2f;
        DrawRing(g, cx, 148);
        DrawFlame(g, cx, 168);

        using var titleFont = new Font("Times New Roman", 36, FontStyle.Bold, GraphicsUnit.Point);
        using var smallFont = new Font("Times New Roman", 14, FontStyle.Regular, GraphicsUnit.Point);
        using var bigFont = new Font("Times New Roman", 28, FontStyle.Bold, GraphicsUnit.Point);
        using var ink = new SolidBrush(Color.FromArgb(242, 214, 140));
        using var shadow = new SolidBrush(Color.FromArgb(160, 0, 0, 0));
        var title = "HEARTHSCREEN";
        var titleSize = g.MeasureString(title, titleFont);
        g.DrawString(title, titleFont, shadow, cx - (titleSize.Width / 2f) + 2, 228);
        g.DrawString(title, titleFont, ink, cx - (titleSize.Width / 2f), 226);

        if (!_instruction)
        {
            var caption = "Kindling the hearth";
            var captionSize = g.MeasureString(caption, smallFont);
            g.DrawString(caption, smallFont, ink, cx - (captionSize.Width / 2f), 292);
            DrawBar(g, cx);
            return;
        }

        var line = "Type /hs show in WoW";
        var lineSize = g.MeasureString(line, bigFont);
        g.DrawString(line, bigFont, shadow, cx - (lineSize.Width / 2f) + 2, 312);
        g.DrawString(line, bigFont, ink, cx - (lineSize.Width / 2f), 310);
        var hint = "Click anywhere to continue";
        var hintSize = g.MeasureString(hint, smallFont);
        using var faint = new SolidBrush(Color.FromArgb(190, 196, 164, 110));
        g.DrawString(hint, smallFont, faint, cx - (hintSize.Width / 2f), 372);
    }

    private void DrawCorner(Graphics g, float x, float y, float dx, float dy)
    {
        using var pen = new Pen(Color.FromArgb(232, 190, 96), 2f);
        g.DrawLine(pen, x, y, x + (dx * 28), y);
        g.DrawLine(pen, x, y, x, y + (dy * 28));
    }

    private void DrawRing(Graphics g, float cx, float cy)
    {
        using var pen = new Pen(Color.FromArgb(210, 176, 84), 2f);
        g.DrawEllipse(pen, cx - 58, cy - 58, 116, 116);
        using var faint = new Pen(Color.FromArgb(90, 196, 150, 70), 1f);
        g.DrawEllipse(faint, cx - 72, cy - 72, 144, 144);
        for (var i = 0; i < 12; i++)
        {
            var angle = (i / 12f) * Math.PI * 2;
            var x1 = cx + (float)Math.Cos(angle) * 62;
            var y1 = cy + (float)Math.Sin(angle) * 62;
            var x2 = cx + (float)Math.Cos(angle) * 70;
            var y2 = cy + (float)Math.Sin(angle) * 70;
            g.DrawLine(pen, x1, y1, x2, y2);
        }
    }

    private void DrawFlame(Graphics g, float cx, float cy)
    {
        var sway = (float)Math.Sin(_flame) * 3f;
        using var outer = new SolidBrush(Color.FromArgb(230, 176, 72, 18));
        using var mid = new SolidBrush(Color.FromArgb(240, 232, 140, 32));
        using var core = new SolidBrush(Color.FromArgb(250, 255, 226, 150));
        g.FillEllipse(outer, cx - 16 + sway, cy - 28, 32, 48);
        g.FillEllipse(mid, cx - 10 + (sway * 0.4f), cy - 18, 20, 34);
        g.FillEllipse(core, cx - 5, cy - 6, 10, 16);
    }

    private void DrawBar(Graphics g, float cx)
    {
        var bar = new RectangleF(cx - 220, 340, 440, 16);
        using var slot = new SolidBrush(Color.FromArgb(40, 24, 14));
        using var edge = new Pen(Color.FromArgb(196, 154, 64), 1f);
        g.FillRectangle(slot, bar);
        g.DrawRectangle(edge, bar.X, bar.Y, bar.Width, bar.Height);
        var fill = Math.Max(0, (_progress / 100f) * (bar.Width - 4));
        if (fill <= 0)
        {
            return;
        }

        var inner = new RectangleF(bar.X + 2, bar.Y + 2, fill, bar.Height - 4);
        using var glow = new LinearGradientBrush(inner, Color.FromArgb(255, 214, 110), Color.FromArgb(176, 92, 24), 0f);
        g.FillRectangle(glow, inner);
    }
}
