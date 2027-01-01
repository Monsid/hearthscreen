using System.Text.RegularExpressions;
using Microsoft.Web.WebView2.WinForms;

namespace Hearthscreen;

internal sealed class OverlayForm : Form
{
    private const int MinWidth = 360;
    private const int MinHeight = 240;

    private readonly WebView2 _video = new() { Dock = DockStyle.Fill };
    private readonly TextBox _link = new();
    private readonly Label _status = new();
    private readonly System.Windows.Forms.Timer _follow = new() { Interval = 80 };

    private IntPtr _wow;
    private uint _wowPid;
    private Point _offset = new(80, 48);
    private bool _dragging;
    private Point _dragGrab;
    private bool _resizing;
    private Size _resizeGrab;
    private Point _resizeStart;
    private string? _pendingId;
    private bool _playerReady;
    private bool _webReady;
    private bool _placed;
    private bool _allowShow;
    private bool _covering;
    private Bitmap? _capture;
    private Rectangle _lastRect;
    private bool _tracking;

    public OverlayForm(string initialLink)
    {
        Text = "Hearthscreen";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = true;
        StartPosition = FormStartPosition.Manual;
        ClientSize = new Size(520, 340);
        BackColor = Color.FromArgb(199, 148, 71);
        Padding = new Padding(2);
        MinimumSize = new Size(100, 70);

        var title = new Panel
        {
            Dock = DockStyle.Top,
            Height = 32,
            BackColor = Color.FromArgb(28, 18, 12),
        };
        title.MouseDown += TitleMouseDown;
        title.MouseMove += TitleMouseMove;
        title.MouseUp += (_, _) => _dragging = false;

        var word = new Label
        {
            Text = "Hearthscreen",
            ForeColor = Color.FromArgb(224, 177, 90),
            BackColor = Color.FromArgb(28, 18, 12),
            AutoSize = true,
            Location = new Point(8, 8),
        };
        word.MouseDown += TitleMouseDown;
        word.MouseMove += TitleMouseMove;
        word.MouseUp += (_, _) => _dragging = false;

        _link.BorderStyle = BorderStyle.None;
        _link.BackColor = Color.FromArgb(12, 8, 6);
        _link.ForeColor = Color.FromArgb(243, 230, 200);
        _link.Location = new Point(110, 8);
        _link.Width = 280;
        _link.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        _link.PlaceholderText = "Paste a YouTube link";
        _link.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Play(_link.Text);
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                ActiveControl = null;
            }
        };

        var close = new Button
        {
            Text = "x",
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.FromArgb(224, 177, 90),
            BackColor = Color.FromArgb(28, 18, 12),
            Size = new Size(28, 24),
            Location = new Point(title.Width - 32, 4),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            TabStop = false,
        };
        close.FlatAppearance.BorderSize = 0;
        close.Click += (_, _) => Close();

        title.Controls.Add(word);
        title.Controls.Add(_link);
        title.Controls.Add(close);
        title.Resize += (_, _) => _link.Width = Math.Max(80, title.Width - 160);

        var grip = new Panel
        {
            Size = new Size(14, 14),
            BackColor = Color.FromArgb(199, 148, 71),
            Cursor = Cursors.SizeNWSE,
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
        };
        grip.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            _resizing = true;
            _resizeGrab = Size;
            _resizeStart = Cursor.Position;
        };
        grip.MouseMove += (_, _) =>
        {
            if (!_resizing)
            {
                return;
            }

            var delta = new Point(Cursor.Position.X - _resizeStart.X, Cursor.Position.Y - _resizeStart.Y);
            Size = new Size(Math.Max(MinWidth, _resizeGrab.Width + delta.X), Math.Max(MinHeight, _resizeGrab.Height + delta.Y));
        };
        grip.MouseUp += (_, _) => _resizing = false;

        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleCenter;
        _status.ForeColor = Color.FromArgb(224, 177, 90);
        _status.BackColor = Color.FromArgb(8, 5, 3);
        _status.Text = "Waiting for Wow.exe";

        var stage = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(8, 5, 3) };
        stage.Controls.Add(_video);
        stage.Controls.Add(_status);
        _video.Visible = false;

        Controls.Add(stage);
        Controls.Add(title);
        Controls.Add(grip);
        grip.Location = new Point(ClientSize.Width - grip.Width - 2, ClientSize.Height - grip.Height - 2);
        grip.BringToFront();
        Resize += (_, _) =>
        {
            grip.Location = new Point(ClientSize.Width - grip.Width - 2, ClientSize.Height - grip.Height - 2);
            grip.BringToFront();
        };

        if (!string.IsNullOrWhiteSpace(initialLink))
        {
            _link.Text = initialLink;
        }

        _follow.Tick += (_, _) => FollowWow();
        _follow.Start();
        Shown += async (_, _) => await InitVideo();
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
                if (!args.IsSuccess)
                {
                    return;
                }

                var source = _video.CoreWebView2.Source ?? "";
                if (!source.StartsWith("https://hearthscreen.app/", StringComparison.Ordinal))
                {
                    return;
                }

                _playerReady = true;
                if (_pendingId != null)
                {
                    _video.CoreWebView2.ExecuteScriptAsync("play('" + _pendingId + "')");
                }
            };
            _webReady = true;
            _status.Visible = false;
            _video.Visible = true;
            if (_pendingId != null || !string.IsNullOrWhiteSpace(_link.Text))
            {
                if (_pendingId == null)
                {
                    Play(_link.Text);
                }
                else
                {
                    ShowPlayer();
                }
            }
            else
            {
                _video.CoreWebView2.NavigateToString(BlankPage);
            }
        }
        catch (Exception ex)
        {
            _status.Text = "Video view failed to start.\n" + ex.Message;
            _status.Visible = true;
        }
    }

    private void Play(string text)
    {
        var id = ParseId(text);
        if (id == null)
        {
            _status.Text = "That is not a YouTube link.";
            _status.Visible = true;
            return;
        }

        _pendingId = id;
        _status.Visible = false;
        _video.Visible = true;
        ShowPlayer();
    }

    private void ShowPlayer()
    {
        if (!_webReady || _video.CoreWebView2 == null)
        {
            return;
        }

        if (!_playerReady)
        {
            _video.CoreWebView2.Navigate("https://hearthscreen.app/player.html");
            return;
        }

        if (_pendingId != null)
        {
            _video.CoreWebView2.ExecuteScriptAsync("play('" + _pendingId + "')");
        }
    }

    private void FollowWow()
    {
        if (_dragging || _resizing)
        {
            return;
        }

        var wow = WowWindow.Find(out var pid);
        if (wow == IntPtr.Zero || !WowWindow.IsWindow(wow))
        {
            _wow = IntPtr.Zero;
            ShowIdle();
            return;
        }

        _wow = wow;
        _wowPid = pid;
        var overWow = WowWindow.IsWowForeground(Handle, _wow, _wowPid) && !WowWindow.IsIconic(_wow);
        if (!overWow)
        {
            Park();
            return;
        }

        if (!WowWindow.GetWindowRect(_wow, out var rect))
        {
            return;
        }

        Rectangle stage;
        try
        {
            var found = FindStage(rect);
            if (found == null)
            {
                Park();
                return;
            }

            stage = found.Value;
        }
        catch
        {
            return;
        }

        RaiseOverWow(stage.X, stage.Y, stage.Width, stage.Height);
    }

    protected override bool ShowWithoutActivation => true;

    protected override void SetVisibleCore(bool value)
    {
        base.SetVisibleCore(_allowShow && value);
    }

    private void ShowIdle()
    {
        if (_covering && IsHandleCreated)
        {
            WowWindow.SetWindowPos(Handle, WowWindow.HwndNotTopmost, 0, 0, 0, 0, WowWindow.SwpNoMove | WowWindow.SwpNoSize | WowWindow.SwpNoActivate);
        }

        _covering = false;
        _tracking = false;
        _lastRect = Rectangle.Empty;
        _allowShow = true;
        if (!Visible)
        {
            if (Location.X < 0 || Location.Y < 0)
            {
                var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 800, 600);
                Location = new Point(area.Left + 80, area.Top + 80);
            }

            Show();
        }
    }

    private void Park()
    {
        if (!_covering && !Visible)
        {
            return;
        }

        _covering = false;
        _tracking = false;
        _lastRect = Rectangle.Empty;
        if (IsHandleCreated)
        {
            WowWindow.SetWindowPos(Handle, WowWindow.HwndNotTopmost, 0, 0, 0, 0, WowWindow.SwpNoMove | WowWindow.SwpNoSize | WowWindow.SwpNoActivate);
        }

        Hide();
    }

    private Rectangle? FindStage(WowWindow.Rect wow)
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

        var stage = FrameTracker.FindStage(_capture);
        if (stage == null)
        {
            return null;
        }

        return new Rectangle(wow.Left + stage.Value.X, wow.Top + stage.Value.Y, stage.Value.Width, stage.Value.Height);
    }

    private void RaiseOverWow(int x, int y, int width, int height)
    {
        var rect = new Rectangle(x, y, width, height);
        if (_tracking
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
        _tracking = true;
    }

    private void TitleMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || sender is not Control control)
        {
            return;
        }

        _dragging = true;
        _dragGrab = control.PointToScreen(e.Location);
        _dragGrab.Offset(-Location.X, -Location.Y);
    }

    private void TitleMouseMove(object? sender, MouseEventArgs e)
    {
        if (!_dragging || sender is not Control control)
        {
            return;
        }

        var screen = control.PointToScreen(e.Location);
        var x = screen.X - _dragGrab.X;
        var y = screen.Y - _dragGrab.Y;
        if (_wow != IntPtr.Zero && WowWindow.GetWindowRect(_wow, out var rect))
        {
            var maxX = Math.Max(rect.Left, rect.Right - Width);
            var maxY = Math.Max(rect.Top, rect.Bottom - Height);
            x = Math.Clamp(x, rect.Left, maxX);
            y = Math.Clamp(y, rect.Top, maxY);
            _offset = new Point(x - rect.Left, y - rect.Top);
            _placed = true;
        }

        Location = new Point(x, y);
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

    private static readonly Regex IdPattern = new("^[\\w-]{11}$", RegexOptions.Compiled);

    private static readonly Regex LinkPattern = new(
        @"youtu\.be/(?<id>[\w-]+)|[?&]v=(?<id>[\w-]+)|/(?:embed|shorts|live|v)/(?<id>[\w-]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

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
          var frame = document.getElementById('player');
          frame.src = 'https://www.youtube.com/embed/' + id + '?autoplay=1&rel=0&modestbranding=1&origin=https%3A%2F%2Fhearthscreen.app';
        }
        </script>
        </body>
        </html>
        """;

    private const string BlankPage = """
        <!doctype html><html><body style="margin:0;background:#080503;color:#e0b15a;font:16px Segoe UI,sans-serif;display:grid;place-items:center;height:100vh">
        <p>Paste a YouTube link in the bar.</p>
        </body></html>
        """;
}
