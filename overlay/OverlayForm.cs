using System.Drawing;
using Microsoft.Web.WebView2.WinForms;

namespace Hearthscreen;

internal sealed class OverlayForm : Form
{
    private readonly WebView2 _video = new() { Dock = DockStyle.Fill };
    private readonly System.Windows.Forms.Timer _follow = new() { Interval = 120 };

    private Bitmap? _capture;
    private IntPtr _wow;
    private uint _wowPid;
    private bool _allowShow;
    private bool _covering;
    private Rectangle _lastRect;
    private string? _pendingId;
    private string? _playingId;
    private string? _candidate;
    private int _candidateHits;
    private int _misses;
    private bool _playerReady;
    private bool _webReady;
    private bool _anchored;
    private Rectangle _anchor;
    private WowWindow.Rect _anchorWow;
    private int _alphaPct = -1;

    public OverlayForm(string initialLink)
    {
        Text = "Hearthscreen";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.Black;
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(640, 360);
        Controls.Add(_video);

        var id = ParseId(initialLink);
        if (id != null)
        {
            _pendingId = id;
        }

        _follow.Tick += (_, _) => FollowWow();
        _follow.Start();
        Shown += async (_, _) => await InitVideo();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var style = base.CreateParams;
            style.ExStyle |= WowWindow.WsExLayered;
            return style;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        WowWindow.SetLayeredWindowAttributes(Handle, 0, 255, WowWindow.LwaAlpha);
        _alphaPct = 100;
    }

    private void ApplyAlpha(int pct)
    {
        if (pct < 25 || pct > 100 || pct == _alphaPct || !IsHandleCreated)
        {
            return;
        }

        _alphaPct = pct;
        WowWindow.SetLayeredWindowAttributes(Handle, 0, (byte)(pct * 255 / 100), WowWindow.LwaAlpha);
    }

    protected override bool ShowWithoutActivation => true;

    protected override void SetVisibleCore(bool value)
    {
        base.SetVisibleCore(_allowShow && value);
    }

    private async Task InitVideo()
    {
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hearthscreen");
            Directory.CreateDirectory(folder);
            var env = await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(null, folder);
            await _video.EnsureCoreWebView2Async(env);
            _video.CoreWebView2.Settings.IsStatusBarEnabled = false;
            _video.CoreWebView2.Settings.AreBrowserAcceleratorKeysEnabled = false;
            _video.CoreWebView2.SetVirtualHostNameToFolderMapping(
                "hearthscreen.app",
                folder,
                Microsoft.Web.WebView2.Core.CoreWebView2HostResourceAccessKind.Allow);
            File.WriteAllText(Path.Combine(folder, "player.html"), PlayerPage);
            _video.CoreWebView2.NavigationCompleted += (_, args) =>
            {
                if (!args.IsSuccess || _video.CoreWebView2 == null)
                {
                    return;
                }

                var source = _video.CoreWebView2.Source ?? "";
                if (!source.StartsWith("https://hearthscreen.app/", StringComparison.Ordinal))
                {
                    return;
                }

                _playerReady = true;
                if (_pendingId != null && _playingId != _pendingId)
                {
                    _playingId = _pendingId;
                    _video.CoreWebView2.ExecuteScriptAsync("play('" + _pendingId + "')");
                }
            };
            _webReady = true;
            if (_pendingId != null)
            {
                ShowPlayer();
            }
        }
        catch (Exception ex)
        {
            Text = ex.Message;
        }
    }

    private void FollowWow()
    {
        var wow = WowWindow.Find(out var pid);
        if (wow == IntPtr.Zero || !WowWindow.IsWindow(wow))
        {
            _wow = IntPtr.Zero;
            Park();
            return;
        }

        _wow = wow;
        _wowPid = pid;
        if (!WowWindow.IsWowForeground(Handle, _wow, _wowPid) || WowWindow.IsIconic(_wow))
        {
            Park();
            return;
        }

        if (!WowWindow.GetWindowRect(_wow, out var rect))
        {
            return;
        }

        if (!Grab(rect))
        {
            return;
        }

        var editing = FrameTracker.IsEditing(_capture!);
        if (_anchored && !editing)
        {
            var dx = rect.Left - _anchorWow.Left;
            var dy = rect.Top - _anchorWow.Top;
            var x = _anchor.X + dx;
            var y = _anchor.Y + dy;
            RaiseOverWow(x, y, _anchor.Width, _anchor.Height);
            _anchor = new Rectangle(x, y, _anchor.Width, _anchor.Height);
            _anchorWow = rect;
            _misses = 0;
            try
            {
                var held = FrameTracker.Find(_capture!);
                if (held != null)
                {
                    var nx = rect.Left + held.Stage.X;
                    var ny = rect.Top + held.Stage.Y;
                    if (!string.IsNullOrEmpty(held.VideoId) && NearAnchor(rect, held))
                    {
                        Accept(held.VideoId);
                    }

                    if (ny > _anchor.Y + 12 && Math.Abs(nx - _anchor.X) < 90)
                    {
                        RaiseOverWow(nx, ny, held.Stage.Width, held.Stage.Height);
                        _anchor = new Rectangle(nx, ny, held.Stage.Width, held.Stage.Height);
                        _anchorWow = rect;
                    }
                }
            }
            catch
            {
                return;
            }

            return;
        }

        TrackedFrame? tracked;
        try
        {
            tracked = FrameTracker.Find(_capture!);
        }
        catch
        {
            return;
        }

        if (tracked == null)
        {
            _misses++;
            if (string.IsNullOrEmpty(_playingId))
            {
                if (_misses > 8)
                {
                    Park();
                }
            }
            else if (_misses == 6 && _covering && _lastRect.Height > 140)
            {
                var cut = Math.Max(48, _lastRect.Height / 5);
                RaiseOverWow(_lastRect.X, _lastRect.Y, _lastRect.Width, Math.Max(120, _lastRect.Height - cut));
            }

            return;
        }

        _misses = 0;
        var screenX = rect.Left + tracked.Stage.X;
        var screenY = rect.Top + tracked.Stage.Y;
        RaiseOverWow(screenX, screenY, tracked.Stage.Width, tracked.Stage.Height);
        _anchored = true;
        _anchor = new Rectangle(screenX, screenY, tracked.Stage.Width, tracked.Stage.Height);
        _anchorWow = rect;
        ApplyAlpha(tracked.Alpha);
        if (!string.IsNullOrEmpty(tracked.VideoId))
        {
            Accept(tracked.VideoId);
        }
    }

    private bool Grab(WowWindow.Rect wow)
    {
        var width = wow.Right - wow.Left;
        var height = wow.Bottom - wow.Top;
        if (width < 80 || height < 80 || width > 8000 || height > 8000)
        {
            return false;
        }

        if (_capture == null || _capture.Width != width || _capture.Height != height)
        {
            _capture?.Dispose();
            _capture = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        }

        using (var graphics = Graphics.FromImage(_capture))
        {
            graphics.CopyFromScreen(wow.Left, wow.Top, 0, 0, new Size(width, height), CopyPixelOperation.SourceCopy);
        }

        return true;
    }

    private bool NearAnchor(WowWindow.Rect wow, TrackedFrame tracked)
    {
        var x = wow.Left + tracked.Stage.X;
        var y = wow.Top + tracked.Stage.Y;
        return Math.Abs(x - _anchor.X) < 40
            && Math.Abs(y - _anchor.Y) < 40
            && Math.Abs(tracked.Stage.Width - _anchor.Width) < 48
            && Math.Abs(tracked.Stage.Height - _anchor.Height) < 48;
    }

    private void Accept(string id)
    {
        if (id == _pendingId)
        {
            return;
        }

        if (id == _candidate)
        {
            _candidateHits++;
        }
        else
        {
            _candidate = id;
            _candidateHits = 1;
        }

        var needed = string.IsNullOrEmpty(_pendingId) ? 2 : 5;
        if (_candidateHits >= needed)
        {
            _pendingId = id;
            ShowPlayer();
        }
    }

    private void ShowPlayer()
    {
        if (!_webReady || _video.CoreWebView2 == null || _pendingId == null)
        {
            return;
        }

        var source = _video.CoreWebView2.Source ?? "";
        if (!_playerReady || !source.StartsWith("https://hearthscreen.app/", StringComparison.Ordinal))
        {
            _playerReady = false;
            _playingId = null;
            _video.CoreWebView2.Navigate("https://hearthscreen.app/player.html");
            return;
        }

        if (_playingId == _pendingId)
        {
            return;
        }

        _playingId = _pendingId;
        _video.CoreWebView2.ExecuteScriptAsync("play('" + _pendingId + "')");
    }

    private void Park()
    {
        if (!_covering && !Visible)
        {
            return;
        }

        _covering = false;
        _lastRect = Rectangle.Empty;
        if (IsHandleCreated)
        {
            WowWindow.SetWindowPos(Handle, WowWindow.HwndNotTopmost, 0, 0, 0, 0, WowWindow.SwpNoMove | WowWindow.SwpNoSize | WowWindow.SwpNoActivate);
        }

        Hide();
    }

    private void RaiseOverWow(int x, int y, int width, int height)
    {
        var rect = new Rectangle(x, y, width, height);
        if (_covering
            && Math.Abs(_lastRect.X - rect.X) < 3
            && Math.Abs(_lastRect.Y - rect.Y) < 3
            && Math.Abs(_lastRect.Width - rect.Width) < 3
            && Math.Abs(_lastRect.Height - rect.Height) < 3)
        {
            return;
        }

        _allowShow = true;
        if (!Visible)
        {
            Show();
        }

        WowWindow.SetWindowPos(Handle, WowWindow.HwndTopmost, x, y, width, height, WowWindow.SwpNoActivate);
        _lastRect = rect;
        _covering = true;
    }

    private static string? ParseId(string text)
    {
        text = text.Trim();
        if (text.Length == 11 && IdPattern.IsMatch(text))
        {
            return text;
        }

        var match = LinkPattern.Match(text);
        if (!match.Success)
        {
            return null;
        }

        var id = match.Groups["id"].Value;
        return id.Length >= 11 && IdPattern.IsMatch(id[..11]) ? id[..11] : null;
    }

    private static readonly System.Text.RegularExpressions.Regex IdPattern = new("^[\\w-]{11}$", System.Text.RegularExpressions.RegexOptions.Compiled);

    private static readonly System.Text.RegularExpressions.Regex LinkPattern = new(
        @"youtu\.be/(?<id>[\w-]+)|[?&]v=(?<id>[\w-]+)|/(?:embed|shorts|live|v)/(?<id>[\w-]+)",
        System.Text.RegularExpressions.RegexOptions.Compiled | System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    private const string PlayerPage = """
        <!doctype html>
        <html>
        <head>
        <meta name="referrer" content="strict-origin-when-cross-origin">
        <style>html,body{margin:0;background:#000;height:100%}iframe{border:0;width:100%;height:100%}</style>
        </head>
        <body>
        <iframe id="player" allow="autoplay; encrypted-media; picture-in-picture; fullscreen" allowfullscreen
          referrerpolicy="strict-origin-when-cross-origin"></iframe>
        <script>
        function play(id) {
          if (window.__hsPlaying === id) return;
          window.__hsPlaying = id;
          var frame = document.getElementById('player');
          frame.src = 'https://www.youtube.com/embed/' + id + '?autoplay=1&rel=0&modestbranding=1&origin=https%3A%2F%2Fhearthscreen.app';
        }
        </script>
        </body>
        </html>
        """;
}
