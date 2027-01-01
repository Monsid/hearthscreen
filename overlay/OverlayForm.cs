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
    private string? _candidate;
    private int _candidateHits;
    private bool _playerReady;
    private bool _webReady;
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
            var options = new Microsoft.Web.WebView2.Core.CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required");
            var env = await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(null, folder, options);
            await _video.EnsureCoreWebView2Async(env);
            _video.CoreWebView2.Settings.IsStatusBarEnabled = false;
            _video.CoreWebView2.Settings.AreBrowserAcceleratorKeysEnabled = false;
            _video.CoreWebView2.Settings.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
            _video.CoreWebView2.SetVirtualHostNameToFolderMapping(
                "hearthscreen.app",
                folder,
                Microsoft.Web.WebView2.Core.CoreWebView2HostResourceAccessKind.Allow);
            File.WriteAllText(Path.Combine(folder, "player.html"), PlayerPage);
            _video.CoreWebView2.WebMessageReceived += (_, args) =>
            {
                var message = args.TryGetWebMessageAsString();
                if (message == "ended")
                {
                    _ = OnEnded();
                }
                else if (message == "login")
                {
                    StartLogin();
                }
            };
            _video.CoreWebView2.NavigationCompleted += async (_, args) =>
            {
                if (!args.IsSuccess || _video.CoreWebView2 == null)
                {
                    return;
                }

                var source = _video.CoreWebView2.Source ?? "";
                if (source.StartsWith("https://hearthscreen.app/", StringComparison.Ordinal))
                {
                    _playerReady = true;
                    if (_pendingId != null)
                    {
                        _video.CoreWebView2.ExecuteScriptAsync("play('" + _pendingId + "')");
                    }

                    return;
                }

                if (source.Contains("youtube.com/watch", StringComparison.OrdinalIgnoreCase))
                {
                    await FitWatchPage();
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

        TrackedFrame? tracked;
        try
        {
            tracked = Capture(rect);
        }
        catch
        {
            return;
        }

        if (tracked?.VideoId == null)
        {
            Park();
            return;
        }

        RaiseOverWow(rect.Left + tracked.Stage.X, rect.Top + tracked.Stage.Y, tracked.Stage.Width, tracked.Stage.Height);
        ApplyAlpha(tracked.Alpha);
        Accept(tracked.VideoId);
    }

    private TrackedFrame? Capture(WowWindow.Rect wow)
    {
        var width = wow.Right - wow.Left;
        var height = wow.Bottom - wow.Top;
        if (width < 80 || height < 80 || width > 8000 || height > 8000)
        {
            return null;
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

        return FrameTracker.Find(_capture);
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

        if (_candidateHits >= 2)
        {
            _pendingId = id;
            ShowPlayer();
        }
    }

    private async Task OnEnded()
    {
        if (_video.CoreWebView2 == null || string.IsNullOrEmpty(_pendingId))
        {
            return;
        }

        if (!await LoggedIn())
        {
            return;
        }

        _video.CoreWebView2.Navigate("https://www.youtube.com/watch?v=" + _pendingId + "&list=RD" + _pendingId + "&autoplay=1");
    }

    private void StartLogin()
    {
        if (_video.CoreWebView2 == null)
        {
            return;
        }

        var next = string.IsNullOrEmpty(_pendingId)
            ? "https://www.youtube.com/"
            : "https://www.youtube.com/watch?v=" + _pendingId + "&list=RD" + _pendingId + "&autoplay=1";
        _video.CoreWebView2.Navigate("https://accounts.google.com/ServiceLogin?service=youtube&continue=" + Uri.EscapeDataString(next));
    }

    private async Task<bool> LoggedIn()
    {
        if (_video.CoreWebView2 == null)
        {
            return false;
        }

        var cookies = await _video.CoreWebView2.CookieManager.GetCookiesAsync("https://www.youtube.com");
        foreach (var cookie in cookies)
        {
            if (cookie.Name is "LOGIN_INFO" or "SAPISID" or "__Secure-1PAPISID")
            {
                return true;
            }
        }

        return false;
    }

    private async Task FitWatchPage()
    {
        for (var i = 0; i < 8; i++)
        {
            await Task.Delay(700);
            if (_video.CoreWebView2 == null)
            {
                return;
            }

            var source = _video.CoreWebView2.Source ?? "";
            if (!source.Contains("youtube.com/watch", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            await _video.CoreWebView2.ExecuteScriptAsync("""
                (function () {
                  if (!document.getElementById('hs-fit')) {
                    var css = document.createElement('style');
                    css.id = 'hs-fit';
                    css.textContent = 'ytd-masthead,#secondary,#comments,#guide,ytd-mini-guide-renderer,#related{display:none!important}ytd-watch-flexy{--ytd-watch-flexy-sidebar-width:0px!important}#primary,ytd-watch-flexy #player{max-width:none!important;width:100%!important}';
                    document.documentElement.appendChild(css);
                  }
                  var btn = document.querySelector('.ytp-autonav-toggle-button');
                  if (btn && btn.getAttribute('aria-checked') === 'false') btn.click();
                })();
                """);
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
            _video.CoreWebView2.Navigate("https://hearthscreen.app/player.html");
            return;
        }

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
        <style>
          html,body{margin:0;background:#000;height:100%;color:#f0d78c;font-family:Georgia,serif}
          iframe{border:0;width:100%;height:100%}
          #end{display:none;position:absolute;inset:0;align-items:center;justify-content:center;flex-direction:column;gap:14px;background:#140e08;text-align:center;padding:24px}
          #end h1{font-size:22px;font-weight:normal;margin:0}
          #end p{margin:0;color:#d9c7a2;font-size:14px;max-width:360px}
          button{background:#3a280f;color:#f3e2ad;border:1px solid #e0b15a;padding:8px 16px;font:inherit;cursor:pointer}
          button.quiet{background:transparent;border-color:#6d5830}
        </style>
        </head>
        <body>
        <iframe id="player" allow="autoplay; encrypted-media; picture-in-picture; fullscreen" allowfullscreen
          referrerpolicy="strict-origin-when-cross-origin"></iframe>
        <div id="end">
          <h1>That's the end of this one</h1>
          <p>Log in to YouTube and it will keep playing what your account would play next.</p>
          <button onclick="login()">Log in to YouTube</button>
          <button class="quiet" onclick="dismiss()">Not now</button>
        </div>
        <script>
        function play(id) {
          window.__hsId = id;
          document.getElementById('end').style.display = 'none';
          var frame = document.getElementById('player');
          frame.style.display = 'block';
          frame.src = 'https://www.youtube.com/embed/' + id + '?autoplay=1&rel=0&modestbranding=1&enablejsapi=1&origin=https%3A%2F%2Fhearthscreen.app';
          setTimeout(hook, 700);
        }
        function hook() {
          var frame = document.getElementById('player');
          if (!frame.contentWindow) return;
          frame.contentWindow.postMessage(JSON.stringify({event:'listening', id:'hs', channel:'widget'}), '*');
          frame.contentWindow.postMessage(JSON.stringify({event:'command', func:'addEventListener', args:['onStateChange'], id:'hs', channel:'widget'}), '*');
        }
        window.addEventListener('message', function (e) {
          var data = e.data;
          if (typeof data === 'string') {
            try { data = JSON.parse(data); } catch (err) { return; }
          }
          if (!data || data.event !== 'onStateChange' || data.info !== 0) return;
          if (window.chrome && window.chrome.webview) window.chrome.webview.postMessage('ended');
          document.getElementById('end').style.display = 'flex';
        });
        function login() {
          if (window.chrome && window.chrome.webview) window.chrome.webview.postMessage('login');
        }
        function dismiss() {
          document.getElementById('end').style.display = 'none';
        }
        </script>
        </body>
        </html>
        """;
}
