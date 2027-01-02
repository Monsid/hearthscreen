using System.Drawing;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Hearthscreen;

internal sealed class OverlayForm : Form
{
    private readonly WebView2 _video = new() { Dock = DockStyle.Fill };
    private readonly Label _boot = new()
    {
        Text = "Starting…",
        TextAlign = ContentAlignment.MiddleCenter,
        ForeColor = Color.FromArgb(224, 176, 74),
        BackColor = Color.FromArgb(20, 16, 10),
        Visible = true,
    };
    private readonly System.Windows.Forms.Timer _follow = new() { Interval = 120 };
    private readonly System.Windows.Forms.Timer _pass = new() { Interval = 30 };
    private bool _seenWow;
    private int _wowMisses;
    private bool _quitting;
    private bool _clickThrough;
    private bool _passing;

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
    private bool _initStarted;
    public event EventHandler? VideoReady;
    private bool _anchored;
    private Rectangle _anchor;
    private WowWindow.Rect _anchorWow;
    private int _alphaPct = -1;
    private bool _editing = true;
    private bool _open = true;
    private bool? _signal;
    private int _place;
    private int _placeSeen = -1;
    private int _placeHits;
    private Form? _greet;
    private bool? _seen;
    private int _seenHits;
    private bool _sizing;
    private double _aspect = 16.0 / 9.0;
    private const int ChromeTop = 40;
    private const int ChromeEdge = 6;
    private readonly Panel _bar = new() { BackColor = Color.FromArgb(28, 22, 14) };
    private readonly Panel _grip = new() { Cursor = Cursors.SizeAll, BackColor = Color.FromArgb(224, 176, 74) };
    private readonly TextBox _link = new() { BorderStyle = BorderStyle.FixedSingle, PlaceholderText = "YouTube link" };
    private readonly Button _back = new() { Text = "<", FlatStyle = FlatStyle.Flat, Enabled = false };
    private readonly Button _forward = new() { Text = ">", FlatStyle = FlatStyle.Flat, Enabled = false };
    private readonly TrackBar _fade = new() { Minimum = 25, Maximum = 100, Value = 100, TickFrequency = 25, SmallChange = 5, LargeChange = 10, AutoSize = false };
    private readonly Button _lock = new() { Text = "Lock", FlatStyle = FlatStyle.Flat };
    private readonly Button _thru = new() { Text = "Click", FlatStyle = FlatStyle.Flat };
    private readonly Button _close = new() { Text = "X", FlatStyle = FlatStyle.Flat };
    private readonly ToolTip _tips = new() { ShowAlways = true, InitialDelay = 350 };
    private Panel? _welcome;
    private bool _welcomeDone;
    private readonly Button _youtube = new() { Text = "YT", FlatStyle = FlatStyle.Flat };
    private readonly Button _twitch = new() { Text = "Twitch", FlatStyle = FlatStyle.Flat };
    private readonly Button _browserBtn = new() { Text = "Browser", FlatStyle = FlatStyle.Flat };
    private string? _pendingBrowse;
    private string? _browserUrl;
    private bool _freeBrowse;
    private CoreWebView2Environment? _env;
    private Form? _loginPopup;

    private readonly DefaultBrowser _browser;

    public OverlayForm(string initialLink, DefaultBrowser browser)
    {
        _browser = browser;
        Text = "Hearthscreen";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.FromArgb(20, 16, 10);
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(960, 40 + 6 + 540);
        Controls.Add(_bar);
        Controls.Add(_video);
        Controls.Add(_boot);
        _boot.Font = new Font(Font.FontFamily, 16, FontStyle.Bold);
        _video.Dock = DockStyle.None;
        _bar.Controls.Add(_grip);
        _bar.Controls.Add(_youtube);
        _bar.Controls.Add(_twitch);
        _bar.Controls.Add(_browserBtn);
        _bar.Controls.Add(_link);
        _bar.Controls.Add(_back);
        _bar.Controls.Add(_forward);
        _bar.Controls.Add(_fade);
        _bar.Controls.Add(_thru);
        _bar.Controls.Add(_lock);
        _bar.Controls.Add(_close);
        _link.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter)
            {
                return;
            }

            e.SuppressKeyPress = true;
            SubmitLink();
        };
        _fade.ValueChanged += (_, _) => ApplyAlpha(_fade.Value);
        _lock.Click += (_, _) =>
        {
            _editing = !_editing;
            _lock.Text = _editing ? "Lock" : "Open";
            RefreshTips();
        };
        _thru.Click += (_, _) =>
        {
            _clickThrough = !_clickThrough;
            _thru.Text = _clickThrough ? "Thru" : "Click";
            _thru.BackColor = _clickThrough ? Color.FromArgb(36, 92, 48) : Color.FromArgb(48, 36, 16);
            if (_clickThrough)
            {
                _pass.Start();
            }
            else
            {
                _pass.Stop();
            }

            ApplyPassThrough();
            RefreshTips();
        };
        _back.Click += (_, _) =>
        {
            if (_video.CoreWebView2?.CanGoBack == true)
            {
                _video.CoreWebView2.GoBack();
            }
        };
        _forward.Click += (_, _) =>
        {
            if (_video.CoreWebView2?.CanGoForward == true)
            {
                _video.CoreWebView2.GoForward();
            }
        };
        _close.Click += (_, _) => QuitByUser();
        _youtube.Click += (_, _) => OpenSite("https://www.youtube.com/");
        _twitch.Click += (_, _) => OpenSite("https://www.twitch.tv/");
        _browserBtn.Click += (_, _) => EnterBrowser();
        _grip.MouseDown += (_, e) => DragWindow(e);
        _bar.MouseDown += (_, e) => DragWindow(e);
        _link.BackColor = Color.FromArgb(12, 10, 8);
        _link.ForeColor = Color.FromArgb(240, 220, 170);
        _lock.ForeColor = Color.FromArgb(240, 220, 170);
        _lock.BackColor = Color.FromArgb(48, 36, 16);
        _thru.ForeColor = Color.FromArgb(210, 230, 210);
        _thru.BackColor = Color.FromArgb(48, 36, 16);
        _back.ForeColor = Color.FromArgb(240, 220, 170);
        _back.BackColor = Color.FromArgb(48, 36, 16);
        _forward.ForeColor = Color.FromArgb(240, 220, 170);
        _forward.BackColor = Color.FromArgb(48, 36, 16);
        _close.ForeColor = Color.FromArgb(240, 210, 160);
        _close.BackColor = Color.FromArgb(48, 28, 16);
        _youtube.ForeColor = Color.FromArgb(240, 220, 170);
        _youtube.BackColor = Color.FromArgb(48, 36, 16);
        _twitch.ForeColor = Color.FromArgb(200, 170, 255);
        _twitch.BackColor = Color.FromArgb(36, 24, 58);
        _browserBtn.ForeColor = Color.FromArgb(210, 230, 210);
        _browserBtn.BackColor = Color.FromArgb(24, 42, 28);
        _fade.BackColor = Color.FromArgb(28, 22, 14);
        _tips.SetToolTip(_youtube, "Open YouTube.");
        _tips.SetToolTip(_twitch, "Open Twitch.");
        _tips.SetToolTip(_browserBtn, "Open any website. Type an address and press Enter.");
        _tips.SetToolTip(_fade, "Opacity. Slide left to make the window more see-through.");
        RefreshTips();
        BuildWelcome();
        Resize += (_, _) => LayoutStreamer();
        LayoutStreamer();

        var id = ParseId(initialLink);
        if (id != null)
        {
            _pendingId = id;
            _link.Text = id;
        }

        _follow.Tick += (_, _) => FollowWow();
        _follow.Start();
        _pass.Tick += (_, _) => ApplyPassThrough();
        Shown += async (_, _) => await InitVideo();
    }

    public void Warmup()
    {
        if (!IsHandleCreated)
        {
            CreateHandle();
        }

        _ = InitVideo();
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

    protected override void OnPaint(PaintEventArgs e)
    {
    }

    private void SubmitLink()
    {
        var text = _link.Text.Trim();
        if (_freeBrowse)
        {
            var url = ToUrl(text);
            if (url != null)
            {
                Browse(url);
            }

            return;
        }

        var site = BrowseTarget(text);
        if (site != null)
        {
            OpenSite(site);
            return;
        }

        var id = ParseId(text);
        if (id == null)
        {
            return;
        }

        _pendingBrowse = null;
        _pendingId = id;
        _candidate = id;
        _candidateHits = 2;
        ShowPlayer();
        _ = LoadAspect(id);
    }

    private void OpenSite(string url)
    {
        _freeBrowse = false;
        _link.PlaceholderText = "YouTube link";
        Browse(url);
    }

    private void EnterBrowser()
    {
        _freeBrowse = true;
        _link.PlaceholderText = "Any site";
        if (!string.IsNullOrWhiteSpace(_browserUrl))
        {
            _link.Text = _browserUrl;
            Browse(_browserUrl);
            return;
        }

        _link.Focus();
        _link.SelectAll();
    }

    private static string? ToUrl(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text == "https://" || text == "http://")
        {
            return null;
        }

        if (text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || text.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return text;
        }

        if (text.Contains('.') && !text.Contains(' '))
        {
            return "https://" + text;
        }

        return "https://www.google.com/search?q=" + Uri.EscapeDataString(text);
    }

    private void Browse(string url)
    {
        _pendingId = null;
        _playingId = null;
        _playerReady = false;
        if (_webReady && _video.CoreWebView2 != null)
        {
            _pendingBrowse = null;
            if (_freeBrowse)
            {
                _browserUrl = url;
            }

            _video.CoreWebView2.Navigate(url);
            return;
        }

        _pendingBrowse = url;
    }

    private static string? BrowseTarget(string text)
    {
        var lower = text.Trim().ToLowerInvariant();
        if (lower is "yt" or "youtube" or "youtube.com" or "www.youtube.com" or "https://youtube.com" or "https://youtube.com/" or "https://www.youtube.com" or "https://www.youtube.com/")
        {
            return "https://www.youtube.com/";
        }

        if (lower is "twitch" or "twitch.tv" or "www.twitch.tv" or "https://twitch.tv" or "https://twitch.tv/" or "https://www.twitch.tv" or "https://www.twitch.tv/")
        {
            return "https://www.twitch.tv/";
        }

        if (lower.Contains("twitch.tv/") && !lower.Contains(' '))
        {
            return lower.StartsWith("http", StringComparison.Ordinal) ? text.Trim() : "https://" + text.Trim().TrimStart('/');
        }

        return null;
    }

    private void DragWindow(MouseEventArgs e)
    {
        if (!_editing || e.Button != MouseButtons.Left)
        {
            return;
        }

        ReleaseCapture();
        SendMessage(Handle, 0xA1, 2, 0);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    protected override void WndProc(ref Message m)
    {
        const int WM_NCHITTEST = 0x84;
        const int WM_SIZING = 0x214;
        const int WM_ENTERSIZEMOVE = 0x0231;
        const int WM_EXITSIZEMOVE = 0x0232;
        if (m.Msg == WM_ENTERSIZEMOVE)
        {
            _sizing = true;
        }
        else if (m.Msg == WM_EXITSIZEMOVE)
        {
            _sizing = false;
            RememberAnchor();
        }
        else if (m.Msg == WM_SIZING)
        {
            FitSizing(m.LParam, m.WParam.ToInt32());
        }
        else if (m.Msg == WM_NCHITTEST && _editing && HitTest(ref m))
        {
            return;
        }

        base.WndProc(ref m);
    }

    private void LayoutStreamer()
    {
        if (_video.IsDisposed)
        {
            return;
        }

        _bar.Bounds = new Rectangle(ChromeEdge, 0, Math.Max(10, ClientSize.Width - (ChromeEdge * 2)), ChromeTop);
        _grip.Bounds = new Rectangle(0, 0, 12, _bar.Height);
        _youtube.Bounds = new Rectangle(16, 6, 36, _bar.Height - 12);
        _twitch.Bounds = new Rectangle(56, 6, 62, _bar.Height - 12);
        _browserBtn.Bounds = new Rectangle(122, 6, 72, _bar.Height - 12);
        _close.Bounds = new Rectangle(_bar.Width - 34, 6, 28, _bar.Height - 12);
        _lock.Bounds = new Rectangle(_close.Left - 74, 6, 68, _bar.Height - 12);
        _thru.Bounds = new Rectangle(_lock.Left - 58, 6, 52, _bar.Height - 12);
        _fade.Bounds = new Rectangle(_thru.Left - 108, 8, 100, _bar.Height - 14);
        _forward.Bounds = new Rectangle(_fade.Left - 38, 6, 32, _bar.Height - 12);
        _back.Bounds = new Rectangle(_forward.Left - 36, 6, 32, _bar.Height - 12);
        _link.Bounds = new Rectangle(200, 8, Math.Max(40, _back.Left - 206), _bar.Height - 16);
        _video.Bounds = new Rectangle(
            ChromeEdge,
            ChromeTop,
            Math.Max(10, ClientSize.Width - (ChromeEdge * 2)),
            Math.Max(10, ClientSize.Height - ChromeTop - ChromeEdge));
        _boot.Bounds = _video.Bounds;
        _boot.BringToFront();
        _bar.BringToFront();
        if (_welcome != null && !_welcomeDone)
        {
            var w = Math.Min(480, Math.Max(280, ClientSize.Width - 48));
            var h = 292;
            _welcome.Bounds = new Rectangle(Math.Max(8, (ClientSize.Width - w) / 2), ChromeTop + 18, w, h);
            _welcome.BringToFront();
            _bar.BringToFront();
        }
    }

    private void RefreshTips()
    {
        _tips.SetToolTip(_thru, _clickThrough
            ? "Clicks pass through the video into WoW. Press to take clicks again."
            : "Clicks land on the video. Press to pass clicks through into WoW.");
        _tips.SetToolTip(_lock, _editing
            ? "Lock the window so it stays put while you move in WoW."
            : "Unlock so you can drag and resize the window again.");
    }

    private void BuildWelcome()
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hearthscreen");
        if (File.Exists(Path.Combine(folder, "welcome.seen")))
        {
            _welcomeDone = true;
        }
    }

    private void PlaceWelcome()
    {
        if (_welcomeDone)
        {
            return;
        }

        if (_greet == null || _greet.IsDisposed)
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hearthscreen");
            var greet = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                StartPosition = FormStartPosition.Manual,
                ShowInTaskbar = false,
                TopMost = true,
                BackColor = Color.FromArgb(28, 22, 14),
                Size = new Size(480, 300),
            };
            greet.Paint += (_, e) =>
            {
                using var pen = new Pen(Color.FromArgb(224, 176, 74), 2);
                e.Graphics.DrawRectangle(pen, 1, 1, greet.Width - 3, greet.Height - 3);
            };
            var title = new Label
            {
                Text = "Welcome to Hearthscreen",
                ForeColor = Color.FromArgb(224, 176, 74),
                BackColor = Color.FromArgb(28, 22, 14),
                Font = new Font(Font.FontFamily, 13, FontStyle.Bold),
                AutoSize = false,
                Bounds = new Rectangle(16, 12, 440, 26),
            };
            var body = new Label
            {
                ForeColor = Color.FromArgb(240, 220, 170),
                BackColor = Color.FromArgb(28, 22, 14),
                AutoSize = false,
                Bounds = new Rectangle(16, 44, 448, 196),
                Text =
                    "Hearthscreen opens when WoW opens, and quits when WoW quits.\n" +
                    "/hs, /hearthscreen or /halfscreen shows and hides this window.\n" +
                    "/hs help prints this again in chat.\n\n" +
                    "YT, Twitch and Browser open those sites.\n" +
                    "Paste a link in the address bar and press Enter.\n" +
                    "< and > go back and forward.\n" +
                    "Opacity fades the window.\n" +
                    "Click lets the video take clicks. Thru passes them into WoW.\n" +
                    "Lock keeps the window still. Open lets you move it again.\n" +
                    "Drag the gold bar to move. Drag the edges to resize. X hides it.",
            };
            var ok = new Button
            {
                Text = "Got it",
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.FromArgb(240, 220, 170),
                BackColor = Color.FromArgb(48, 36, 16),
                Bounds = new Rectangle(16, 252, 84, 28),
            };
            ok.Click += (_, _) =>
            {
                try
                {
                    Directory.CreateDirectory(folder);
                    File.WriteAllText(Path.Combine(folder, "welcome.seen"), "1");
                }
                catch
                {
                    // Still hide it for this run.
                }

                _welcomeDone = true;
                greet.Close();
            };
            greet.Controls.Add(title);
            greet.Controls.Add(body);
            greet.Controls.Add(ok);
            greet.FormClosed += (_, _) =>
            {
                if (ReferenceEquals(_greet, greet))
                {
                    _greet = null;
                }
            };
            _greet = greet;
            greet.Show(this);
        }

        _greet.Location = new Point(Left + Math.Max(8, (Width - _greet.Width) / 2), Top + ChromeTop + 18);
        if (_greet.IsHandleCreated)
        {
            WowWindow.SetWindowPos(_greet.Handle, WowWindow.HwndTopmost, 0, 0, 0, 0, WowWindow.SwpNoMove | WowWindow.SwpNoSize | WowWindow.SwpNoActivate);
        }
    }

    private bool HitTest(ref Message m)
    {
        var packed = m.LParam.ToInt32();
        var screen = new Point((short)(packed & 0xFFFF), (short)((packed >> 16) & 0xFFFF));
        var p = PointToClient(screen);
        const int grip = 8;
        var width = ClientSize.Width;
        var height = ClientSize.Height;
        var left = p.X < grip;
        var right = p.X >= width - grip;
        var top = p.Y < grip;
        var bottom = p.Y >= height - grip;
        var hit = 0;
        if (top && left)
        {
            hit = 13;
        }
        else if (top && right)
        {
            hit = 14;
        }
        else if (bottom && left)
        {
            hit = 16;
        }
        else if (bottom && right)
        {
            hit = 17;
        }
        else if (left)
        {
            hit = 10;
        }
        else if (right)
        {
            hit = 11;
        }
        else if (top)
        {
            hit = 12;
        }
        else if (bottom)
        {
            hit = 15;
        }
        else if (p.Y < ChromeTop)
        {
            hit = 2;
        }

        if (hit == 0)
        {
            return false;
        }

        m.Result = (IntPtr)hit;
        return true;
    }

    private void FitSizing(IntPtr lParam, int edge)
    {
        var rect = System.Runtime.InteropServices.Marshal.PtrToStructure<RectBox>(lParam);
        var width = Math.Max(320, rect.Right - rect.Left);
        var height = ChromeTop + ChromeEdge + (int)Math.Round((width - (ChromeEdge * 2)) / _aspect);
        const int leftEdge = 1;
        const int topEdge = 3;
        const int topLeft = 4;
        const int topRight = 5;
        const int bottomLeft = 7;
        if (edge is topEdge or topLeft or topRight)
        {
            rect.Top = rect.Bottom - height;
        }
        else
        {
            rect.Bottom = rect.Top + height;
        }

        if (edge is leftEdge or topLeft or bottomLeft)
        {
            rect.Left = rect.Right - width;
        }
        else
        {
            rect.Right = rect.Left + width;
        }

        System.Runtime.InteropServices.Marshal.StructureToPtr(rect, lParam, false);
    }

    private void RememberAnchor()
    {
        _anchored = true;
        _anchor = Bounds;
        if (_wow != IntPtr.Zero && WowWindow.GetWindowRect(_wow, out var rect))
        {
            _anchorWow = rect;
        }
    }

    private Size StreamSize()
    {
        const int videoW = 960;
        var videoH = (int)Math.Round(videoW / _aspect);
        return new Size(videoW + (ChromeEdge * 2), videoH + ChromeTop + ChromeEdge);
    }

    private async Task LoadAspect(string id)
    {
        var aspect = 16.0 / 9.0;
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
            var address = "https://www.youtube.com/oembed?format=json&url="
                + Uri.EscapeDataString("https://www.youtube.com/watch?v=" + id);
            var json = await http.GetStringAsync(address);
            var thumbW = MatchNumber(json, "thumbnail_width");
            var thumbH = MatchNumber(json, "thumbnail_height");
            if (thumbW > 0 && thumbH > 0)
            {
                aspect = thumbW / (double)thumbH;
            }
        }
        catch
        {
            return;
        }

        if (aspect < 0.3 || aspect > 3.5 || _sizing)
        {
            return;
        }

        _aspect = aspect;
        if (!IsHandleCreated || !_anchored || _sizing)
        {
            return;
        }

        var videoW = Math.Max(320, _anchor.Width - (ChromeEdge * 2));
        var videoH = (int)Math.Round(videoW / _aspect);
        var width = videoW + (ChromeEdge * 2);
        var height = videoH + ChromeTop + ChromeEdge;
        var centerX = _anchor.X + (_anchor.Width / 2);
        var centerY = _anchor.Y + (_anchor.Height / 2);
        var next = new Rectangle(centerX - (width / 2), centerY - (height / 2), width, height);
        try
        {
            BeginInvoke(() =>
            {
                if (_sizing)
                {
                    return;
                }

                Bounds = next;
                RememberAnchor();
            });
        }
        catch
        {
            return;
        }
    }

    private static int MatchNumber(string json, string name)
    {
        var token = "\"" + name + "\":";
        var at = json.IndexOf(token, StringComparison.Ordinal);
        if (at < 0)
        {
            return 0;
        }

        at += token.Length;
        var end = at;
        while (end < json.Length && char.IsDigit(json[end]))
        {
            end++;
        }

        return int.TryParse(json[at..end], out var value) ? value : 0;
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct RectBox
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    protected override bool ShowWithoutActivation => true;

    protected override void SetVisibleCore(bool value)
    {
        base.SetVisibleCore(_allowShow && value);
    }

    private async Task<Microsoft.Web.WebView2.Core.CoreWebView2Environment> CreateVideoEnvironment(string privateFolder)
    {
        if (_browser.IsEdge && System.Diagnostics.Process.GetProcessesByName("msedge").Length == 0)
        {
            var edge = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Edge", "User Data");
            if (Directory.Exists(edge))
            {
                try
                {
                    return await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(null, edge);
                }
                catch
                {
                    // The Edge profile is locked. Use the private one.
                }
            }
        }

        return await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(null, privateFolder);
    }

    private async Task InitVideo()
    {
        if (_initStarted)
        {
            return;
        }

        _initStarted = true;
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hearthscreen");
            Directory.CreateDirectory(folder);
            var env = await CreateVideoEnvironment(folder);
            _env = env;
            var sharedEdge = env.UserDataFolder.Contains(@"Microsoft\Edge\User Data", StringComparison.OrdinalIgnoreCase);
            await _video.EnsureCoreWebView2Async(env);
            if (!sharedEdge)
            {
                try
                {
                    _video.CoreWebView2.Profile.IsGeneralAutofillEnabled = true;
                    _video.CoreWebView2.Profile.IsPasswordAutosaveEnabled = true;
                    _video.CoreWebView2.Profile.PreferredTrackingPreventionLevel = CoreWebView2TrackingPreventionLevel.None;
                }
                catch
                {
                    // Older runtimes ignore saved passwords. Login still works.
                }
            }
            _video.CoreWebView2.Settings.IsStatusBarEnabled = false;
            _video.CoreWebView2.Settings.AreBrowserAcceleratorKeysEnabled = false;
            _video.CoreWebView2.SetVirtualHostNameToFolderMapping(
                "hearthscreen.app",
                folder,
                Microsoft.Web.WebView2.Core.CoreWebView2HostResourceAccessKind.Allow);
            File.WriteAllText(Path.Combine(folder, "player.html"), PlayerPage);
            var core = _video.CoreWebView2;
            await PrepareView(core);
            core.HistoryChanged += (_, _) => UpdateHistory();
            core.NewWindowRequested += (_, e) =>
            {
                var uri = e.Uri ?? "";
                if (!string.IsNullOrWhiteSpace(uri) && ParseId(uri) != null && !IsLoginUri(uri))
                {
                    e.Handled = true;
                    BeginInvoke(() => OpenHere(uri));
                    return;
                }

                var deferral = e.GetDeferral();
                _ = OpenLoginPopup(e, deferral);
            };
            core.NavigationStarting += (_, e) =>
            {
                var uri = e.Uri ?? "";
                var here = _video.CoreWebView2?.Source ?? "";
                if (uri.StartsWith("https://hearthscreen.app/", StringComparison.OrdinalIgnoreCase) || IsWatchSite(uri))
                {
                    return;
                }

                if (IsLoginUri(here) && uri.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                if (_freeBrowse && (uri.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || uri.StartsWith("http://", StringComparison.OrdinalIgnoreCase)))
                {
                    return;
                }

                e.Cancel = true;
                BeginInvoke(() => PlayInside(uri));
            };
            core.FrameNavigationStarting += (_, e) =>
            {
                var top = _video.CoreWebView2?.Source ?? "";
                if (!top.StartsWith("https://hearthscreen.app/", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                var uri = e.Uri ?? "";
                if (uri.Contains("/embed/", StringComparison.OrdinalIgnoreCase)
                    || uri.Contains("hearthscreen.app", StringComparison.OrdinalIgnoreCase)
                    || uri.StartsWith("about:", StringComparison.OrdinalIgnoreCase)
                    || IsLoginUri(uri))
                {
                    return;
                }

                if (ParseId(uri) == null && !uri.Contains("youtube.com", StringComparison.OrdinalIgnoreCase) && !uri.Contains("youtu.be", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                e.Cancel = true;
                BeginInvoke(() => PlayInside(uri));
            };
            _video.CoreWebView2.NavigationCompleted += (_, args) =>
            {
                if (!args.IsSuccess || _video.CoreWebView2 == null)
                {
                    return;
                }

                var source = _video.CoreWebView2.Source ?? "";
                if (_freeBrowse && source.StartsWith("http", StringComparison.OrdinalIgnoreCase) && !_link.Focused)
                {
                    _browserUrl = source;
                    _link.Text = source;
                }

                UpdateHistory();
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
            if (_pendingBrowse != null)
            {
                var url = _pendingBrowse;
                _pendingBrowse = null;
                core.Navigate(url);
            }
            else if (_pendingId != null)
            {
                ShowPlayer();
            }

            _boot.Visible = false;
            VideoReady?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _initStarted = false;
            _boot.Text = "Could not start.\n" + ex.Message;
            VideoReady?.Invoke(this, EventArgs.Empty);
        }
    }

    private void UpdateHistory()
    {
        var core = _video.CoreWebView2;
        _back.Enabled = core?.CanGoBack == true;
        _forward.Enabled = core?.CanGoForward == true;
    }

    private void ApplyPassThrough()
    {
        if (!IsHandleCreated)
        {
            return;
        }

        var pass = false;
        if (_clickThrough && Visible && Control.MouseButtons == MouseButtons.None && WowWindow.GetCursorPos(out var cursor))
        {
            var bar = _bar.RectangleToScreen(_bar.ClientRectangle);
            bar.Inflate(6, 8);
            var overUi = bar.Contains(cursor.X, cursor.Y);
            if (!overUi && _welcome != null && _welcome.Visible)
            {
                var card = _welcome.RectangleToScreen(_welcome.ClientRectangle);
                overUi = card.Contains(cursor.X, cursor.Y);
            }

            pass = !overUi;
        }

        if (pass == _passing)
        {
            return;
        }

        _passing = pass;
        var style = WowWindow.GetWindowLongPtr(Handle, WowWindow.GwlExStyle).ToInt64();
        const long transparent = 0x20;
        style = pass ? style | transparent : style & ~transparent;
        WowWindow.SetWindowLongPtr(Handle, WowWindow.GwlExStyle, new IntPtr(style));
    }

    private void FollowWow()
    {
        ApplyPassThrough();
        CheckWake();
        var wow = WowWindow.Find(out var pid);
        if (wow == IntPtr.Zero || !WowWindow.IsWindow(wow))
        {
            _wow = IntPtr.Zero;
            _wowMisses++;
            if (_seenWow && _wowMisses >= 8 && !WowStillRunning())
            {
                QuitBecauseWowClosed();
                return;
            }

            Park();
            return;
        }

        _seenWow = true;
        _wowMisses = 0;
        _wow = wow;
        _wowPid = pid;
        if (WowWindow.IsIconic(_wow) || !WowWindow.IsOnScreen(_wow, Handle, _loginPopup is { IsHandleCreated: true } ? _loginPopup.Handle : IntPtr.Zero))
        {
            Park();
            return;
        }

        if (!WowWindow.IsWowForeground(Handle, _wow, _wowPid))
        {
            if (_open && _place != 2 && _anchored)
            {
                RaiseOverWow(_anchor.X, _anchor.Y, _anchor.Width, _anchor.Height);
            }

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

        MarkerSignal? signal = null;
        try
        {
            signal = FrameTracker.ReadMarker(_capture!);
        }
        catch
        {
            signal = null;
        }

        if (signal != null)
        {
            var open = signal.Value.Open;
            if (_seen == open)
            {
                _seenHits++;
            }
            else
            {
                _seen = open;
                _seenHits = 1;
            }

            if (_seenHits >= 2 && _signal != open)
            {
                _open = _signal == null ? open : !_open;
                _signal = open;
            }

            if (_placeSeen == signal.Value.Place)
            {
                _placeHits++;
            }
            else
            {
                _placeSeen = signal.Value.Place;
                _placeHits = 1;
            }

            if (_placeHits >= 2)
            {
                _place = _placeSeen;
            }
        }

        if (!_open || _place == 2)
        {
            Park();
            return;
        }

        if (_sizing)
        {
            return;
        }

        HoldAnchor(rect);
        if (_place == 1)
        {
            var x = rect.Right - _anchor.Width - 20;
            var y = _anchor.Y;
            var minY = rect.Top + 12;
            var maxY = Math.Max(minY, rect.Bottom - _anchor.Height - 12);
            if (y < minY)
            {
                y = minY;
            }

            if (y > maxY)
            {
                y = maxY;
            }

            if (x < rect.Left)
            {
                x = rect.Left;
            }

            RaiseOverWow(x, y, _anchor.Width, _anchor.Height);
            return;
        }

        RaiseOverWow(_anchor.X, _anchor.Y, _anchor.Width, _anchor.Height);
    }

    private void HoldAnchor(WowWindow.Rect rect)
    {
        if (!_anchored)
        {
            var size = StreamSize();
            var screen = WowSize(rect);
            var x = rect.Left + Math.Max(0, (screen.Width - size.Width) / 2);
            var y = rect.Top + Math.Max(0, (screen.Height - size.Height) / 2);
            _anchor = new Rectangle(x, y, size.Width, size.Height);
            _anchorWow = rect;
            _anchored = true;
            return;
        }

        var dx = rect.Left - _anchorWow.Left;
        var dy = rect.Top - _anchorWow.Top;
        _anchor = new Rectangle(_anchor.X + dx, _anchor.Y + dy, _anchor.Width, _anchor.Height);
        _anchorWow = rect;
    }

    private static Size WowSize(WowWindow.Rect rect)
    {
        return new Size(Math.Max(1, rect.Right - rect.Left), Math.Max(1, rect.Bottom - rect.Top));
    }

    private void ReadLink()
    {
        if (_capture == null)
        {
            return;
        }

        TrackedFrame? tracked;
        try
        {
            tracked = FrameTracker.Find(_capture);
        }
        catch
        {
            return;
        }

        if (tracked == null)
        {
            return;
        }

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
            _ = LoadAspect(id);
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

    private void CheckWake()
    {
        var wake = Watcher.WakeFlag();
        if (!File.Exists(wake))
        {
            return;
        }

        try
        {
            File.Delete(wake);
        }
        catch
        {
            return;
        }

        _open = true;
    }

    private bool WowStillRunning()
    {
        if (_wowPid != 0)
        {
            try
            {
                _ = System.Diagnostics.Process.GetProcessById((int)_wowPid);
                return true;
            }
            catch
            {
                return false;
            }
        }

        foreach (var name in new[] { "Wow", "WowClassic", "Wow-64", "WowClassic-64" })
        {
            if (System.Diagnostics.Process.GetProcessesByName(name).Length > 0)
            {
                return true;
            }
        }

        return false;
    }

    private void QuitByUser()
    {
        if (_quitting)
        {
            return;
        }

        _quitting = true;
        try
        {
            var flag = Watcher.QuitFlag();
            Directory.CreateDirectory(Path.GetDirectoryName(flag)!);
            File.WriteAllText(flag, _wowPid == 0 ? "quit" : _wowPid.ToString());
        }
        catch
        {
            // Quitting still matters more than remembering it.
        }

        Application.Exit();
    }

    private void QuitBecauseWowClosed()
    {
        if (_quitting)
        {
            return;
        }

        _quitting = true;
        Application.Exit();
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
        PlaceWelcome();
        if (_loginPopup != null && !_loginPopup.IsDisposed && _loginPopup.IsHandleCreated)
        {
            WowWindow.SetWindowPos(_loginPopup.Handle, WowWindow.HwndTopmost, 0, 0, 0, 0, WowWindow.SwpNoMove | WowWindow.SwpNoSize | WowWindow.SwpNoActivate);
        }
    }

    private async Task OpenLoginPopup(CoreWebView2NewWindowRequestedEventArgs e, CoreWebView2Deferral deferral)
    {
        var popup = new Form
        {
            Text = "Sign in",
            StartPosition = FormStartPosition.CenterScreen,
            Size = new Size(480, 720),
            ShowInTaskbar = true,
            TopMost = true,
        };
        var view = new WebView2 { Dock = DockStyle.Fill };
        popup.Controls.Add(view);
        var sawLogin = false;
        string? landed = null;
        try
        {
            _loginPopup = popup;
            popup.Show();
            popup.Activate();
            await view.EnsureCoreWebView2Async(_env);
            await PrepareView(view.CoreWebView2);
            try
            {
                view.CoreWebView2.Profile.PreferredTrackingPreventionLevel = CoreWebView2TrackingPreventionLevel.None;
            }
            catch
            {
                // The runtime keeps its default cookie policy.
            }

            view.CoreWebView2.NavigationStarting += (_, nav) =>
            {
                if (IsLoginUri(nav.Uri ?? ""))
                {
                    sawLogin = true;
                }
            };
            view.CoreWebView2.NavigationCompleted += (_, nav) =>
            {
                if (!nav.IsSuccess)
                {
                    return;
                }

                var source = view.CoreWebView2?.Source ?? "";
                if (!sawLogin || !IsSignedInLanding(source) || popup.IsDisposed)
                {
                    return;
                }

                landed = source;
                popup.Close();
            };
            view.CoreWebView2.WindowCloseRequested += (_, _) =>
            {
                if (!popup.IsDisposed)
                {
                    popup.Close();
                }
            };
            view.CoreWebView2.NewWindowRequested += (_, next) =>
            {
                var deferral = next.GetDeferral();
                _ = OpenLoginPopup(next, deferral);
            };
            popup.FormClosed += (_, _) =>
            {
                if (ReferenceEquals(_loginPopup, popup))
                {
                    _loginPopup = null;
                }

                if (!sawLogin)
                {
                    return;
                }

                try
                {
                    FinishLogin(landed);
                }
                catch
                {
                    // The video window was already closed.
                }
            };
            e.NewWindow = view.CoreWebView2;
            e.Handled = true;
        }
        finally
        {
            deferral.Complete();
        }
    }

    private static async Task PrepareView(CoreWebView2 core)
    {
        core.Settings.IsStatusBarEnabled = false;
        try
        {
            core.Profile.PreferredTrackingPreventionLevel = CoreWebView2TrackingPreventionLevel.None;
        }
        catch
        {
            // Older runtimes keep their default cookie policy.
        }

        await core.AddScriptToExecuteOnDocumentCreatedAsync(
            """
            (() => {
              const deny = () => Promise.reject(new DOMException('Not allowed', 'NotAllowedError'));
              try {
                if (window.PublicKeyCredential) {
                  PublicKeyCredential.isConditionalMediationAvailable = () => Promise.resolve(false);
                  PublicKeyCredential.isUserVerifyingPlatformAuthenticatorAvailable = () => Promise.resolve(false);
                }
              } catch (e) {}
              const creds = navigator.credentials;
              if (!creds || !creds.get) return;
              const get = creds.get.bind(creds);
              creds.get = (opts) => (opts && (opts.mediation === 'conditional' || opts.mediation === 'immediate' || opts.publicKey)) ? deny() : get(opts);
            })();
            """);
    }

    private void FinishLogin(string? landed)
    {
        var core = _video.CoreWebView2;
        if (core == null)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(landed) && IsSignedInLanding(landed))
        {
            _pendingId = null;
            _playingId = null;
            _playerReady = false;
            core.Navigate(landed);
            return;
        }

        var current = core.Source ?? "";
        var home = current.Contains("twitch.tv", StringComparison.OrdinalIgnoreCase)
            ? "https://www.twitch.tv/"
            : "https://www.youtube.com/";
        _pendingId = null;
        _playingId = null;
        _playerReady = false;
        core.Navigate(home);
    }

    private static bool IsSignedInLanding(string uri)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var parsed) || IsLoginUri(uri))
        {
            return false;
        }

        var host = parsed.Host.ToLowerInvariant();
        var path = parsed.AbsolutePath.ToLowerInvariant();
        if (host.EndsWith("youtube.com", StringComparison.Ordinal) || host == "youtu.be")
        {
            return path is "/" or "/feed" or "/feed/subscriptions" or "/feed/you" || path.StartsWith("/watch", StringComparison.Ordinal);
        }

        if (host.EndsWith("twitch.tv", StringComparison.Ordinal))
        {
            return path is "/" || !path.Contains("login", StringComparison.Ordinal);
        }

        return false;
    }

    private static bool IsLoginUri(string uri)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var parsed))
        {
            return false;
        }

        var host = parsed.Host.ToLowerInvariant();
        var path = parsed.AbsolutePath.ToLowerInvariant();
        return host is "accounts.google.com" or "accounts.youtube.com" or "signin.google.com" or "myaccount.google.com"
            || host is "id.twitch.tv" or "passport.twitch.tv"
            || (host.EndsWith("twitch.tv", StringComparison.Ordinal) && path.Contains("login"))
            || path.Contains("/signin")
            || path.Contains("/servicelogin");
    }

    private void OpenHere(string? uri)
    {
        if (string.IsNullOrWhiteSpace(uri))
        {
            return;
        }

        if (_video.CoreWebView2 != null && (_freeBrowse || IsWatchSite(uri)) &&
            (uri.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || uri.StartsWith("http://", StringComparison.OrdinalIgnoreCase)))
        {
            _pendingId = null;
            _playingId = null;
            _playerReady = false;
            if (_freeBrowse)
            {
                _browserUrl = uri;
            }

            _video.CoreWebView2.Navigate(uri);
            return;
        }

        PlayInside(uri);
    }

    private static bool IsWatchSite(string uri)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var parsed))
        {
            return false;
        }

        var host = parsed.Host.ToLowerInvariant();
        return host is "youtube.com" or "youtu.be" or "google.com" or "twitch.tv"
            || host.EndsWith(".youtube.com", StringComparison.Ordinal)
            || host.EndsWith(".youtu.be", StringComparison.Ordinal)
            || host.EndsWith(".youtube-nocookie.com", StringComparison.Ordinal)
            || host.EndsWith(".google.com", StringComparison.Ordinal)
            || host.EndsWith(".googleapis.com", StringComparison.Ordinal)
            || host.EndsWith(".gstatic.com", StringComparison.Ordinal)
            || host.EndsWith(".googleusercontent.com", StringComparison.Ordinal)
            || host.EndsWith(".ggpht.com", StringComparison.Ordinal)
            || host.EndsWith(".twitch.tv", StringComparison.Ordinal)
            || host.EndsWith(".ttvnw.net", StringComparison.Ordinal)
            || host.EndsWith(".jtvnw.net", StringComparison.Ordinal);
    }

    private void PlayInside(string? uri)
    {
        var id = ParseId(uri ?? "");
        if (id == null)
        {
            return;
        }

        _pendingId = id;
        _link.Text = id;
        ShowPlayer();
        _ = LoadAspect(id);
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
