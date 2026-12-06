using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using VictusBattery.Core;

namespace VictusBattery.TrayApp
{
    internal static class ThemeStorage
    {
        private static readonly string ThemeDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "VictusPilLimiter");

        private static readonly string ThemeFilePath = Path.Combine(ThemeDir, "ui-theme.txt");

        public static bool LoadIsDark()
        {
            try
            {
                if (!File.Exists(ThemeFilePath))
                {
                    return true;
                }

                string content = File.ReadAllText(ThemeFilePath, Encoding.UTF8);
                if (content != null && string.Equals(content.Trim(), "light", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }
            catch
            {
            }

            return true;
        }

        public static void SaveIsDark(bool isDark)
        {
            try
            {
                if (!Directory.Exists(ThemeDir))
                {
                    Directory.CreateDirectory(ThemeDir);
                }

                File.WriteAllText(ThemeFilePath, isDark ? "dark" : "light", Encoding.UTF8);
            }
            catch
            {
            }
        }
    }

    internal sealed class ThemePalette
    {
        public bool IsDark;
        public Color Bg;
        public Color CardBg;
        public Color CardBorder;
        public Color InputBg;
        public Color Text;
        public Color MutedText;
        public Color Accent;
        public Color Emerald;
        public Color Amber;
        public Color Red;

        public Color BannerBg;
        public Color BannerBorder;
        public Color BannerText;

        public Color PrimaryBtnBg;
        public Color PrimaryBtnBorder;
        public Color PrimaryBtnFore;

        public Color SecondaryBtnBg;
        public Color SecondaryBtnBorder;
        public Color SecondaryBtnFore;

        public Color GhostBtnBg;
        public Color GhostBtnBorder;
        public Color GhostBtnFore;

        public Color BypassActiveBg;
        public Color BypassActiveBorder;
        public Color BypassActiveFore;

        public Color DangerBtnBg;
        public Color DangerBtnBorder;
        public Color DangerBtnFore;

        public Color PresetActiveBg;
        public Color PresetActiveBorder;
        public Color PresetActiveFore;

        public Color ToggleHoverBg;
        public Color MarkerColor;

        public static ThemePalette Dark()
        {
            ThemePalette p = new ThemePalette();
            p.IsDark = true;
            p.Bg = Color.FromArgb(15, 20, 30);
            p.CardBg = Color.FromArgb(24, 32, 47);
            p.CardBorder = Color.FromArgb(40, 52, 75);
            p.InputBg = Color.FromArgb(17, 23, 35);
            p.Text = Color.FromArgb(241, 245, 249);
            p.MutedText = Color.FromArgb(148, 163, 184);
            p.Accent = Color.FromArgb(0, 198, 255);
            p.Emerald = Color.FromArgb(34, 197, 94);
            p.Amber = Color.FromArgb(245, 158, 11);
            p.Red = Color.FromArgb(239, 68, 68);

            p.BannerBg = Color.FromArgb(20, 39, 58);
            p.BannerBorder = Color.FromArgb(0, 140, 190);
            p.BannerText = Color.FromArgb(215, 236, 250);

            p.PrimaryBtnBg = Color.FromArgb(0, 148, 200);
            p.PrimaryBtnBorder = Color.FromArgb(0, 198, 255);
            p.PrimaryBtnFore = Color.White;

            p.SecondaryBtnBg = Color.FromArgb(38, 48, 68);
            p.SecondaryBtnBorder = Color.FromArgb(66, 80, 106);
            p.SecondaryBtnFore = p.Text;

            p.GhostBtnBg = Color.FromArgb(29, 38, 56);
            p.GhostBtnBorder = Color.FromArgb(56, 68, 92);
            p.GhostBtnFore = p.MutedText;

            p.BypassActiveBg = Color.FromArgb(120, 72, 14);
            p.BypassActiveBorder = p.Amber;
            p.BypassActiveFore = Color.White;

            p.DangerBtnBg = Color.FromArgb(180, 42, 42);
            p.DangerBtnBorder = p.Red;
            p.DangerBtnFore = Color.White;

            p.PresetActiveBg = Color.FromArgb(14, 58, 78);
            p.PresetActiveBorder = p.Accent;
            p.PresetActiveFore = p.Accent;

            p.ToggleHoverBg = Color.FromArgb(34, 45, 66);
            p.MarkerColor = Color.FromArgb(235, 255, 255, 255);
            return p;
        }

        public static ThemePalette Light()
        {
            ThemePalette p = new ThemePalette();
            p.IsDark = false;
            p.Bg = Color.FromArgb(243, 246, 251);
            p.CardBg = Color.FromArgb(255, 255, 255);
            p.CardBorder = Color.FromArgb(213, 223, 236);
            p.InputBg = Color.FromArgb(248, 250, 252);
            p.Text = Color.FromArgb(15, 23, 42);
            p.MutedText = Color.FromArgb(100, 116, 139);
            p.Accent = Color.FromArgb(2, 132, 199);
            p.Emerald = Color.FromArgb(21, 128, 61);
            p.Amber = Color.FromArgb(180, 83, 9);
            p.Red = Color.FromArgb(220, 38, 38);

            p.BannerBg = Color.FromArgb(224, 242, 254);
            p.BannerBorder = Color.FromArgb(125, 211, 252);
            p.BannerText = Color.FromArgb(12, 74, 110);

            p.PrimaryBtnBg = Color.FromArgb(2, 132, 199);
            p.PrimaryBtnBorder = Color.FromArgb(3, 105, 161);
            p.PrimaryBtnFore = Color.White;

            p.SecondaryBtnBg = Color.FromArgb(241, 245, 249);
            p.SecondaryBtnBorder = Color.FromArgb(203, 213, 225);
            p.SecondaryBtnFore = p.Text;

            p.GhostBtnBg = Color.FromArgb(248, 250, 252);
            p.GhostBtnBorder = Color.FromArgb(203, 213, 225);
            p.GhostBtnFore = p.MutedText;

            p.BypassActiveBg = Color.FromArgb(254, 243, 199);
            p.BypassActiveBorder = p.Amber;
            p.BypassActiveFore = Color.FromArgb(146, 64, 14);

            p.DangerBtnBg = p.Red;
            p.DangerBtnBorder = Color.FromArgb(185, 28, 28);
            p.DangerBtnFore = Color.White;

            p.PresetActiveBg = Color.FromArgb(224, 242, 254);
            p.PresetActiveBorder = p.Accent;
            p.PresetActiveFore = Color.FromArgb(3, 105, 161);

            p.ToggleHoverBg = Color.FromArgb(226, 232, 240);
            p.MarkerColor = Color.FromArgb(220, 15, 23, 42);
            return p;
        }

        public static ThemePalette For(bool isDark)
        {
            return isDark ? Dark() : Light();
        }
    }

    internal sealed class TrayApplicationContext : ApplicationContext
    {
        private const string ShowWindowEventName = @"Local\VictusPilKontrolShowEvent";
        private const int PollIntervalMs = 3000;
        private const int IpcTimeoutMs = 1500;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        private readonly Control _uiInvoker;
        private readonly NotifyIcon _notifyIcon;
        private readonly ContextMenuStrip _contextMenu;
        private readonly ToolStripMenuItem _menuOpenItem;
        private readonly ToolStripMenuItem _menuToggleProtectionItem;
        private readonly ToolStripMenuItem _menuToggleBypassItem;
        private readonly ToolStripMenuItem _menuExitItem;

        private readonly ManualResetEvent _stopEvent;
        private readonly AutoResetEvent _pollNowEvent;
        private EventWaitHandle _showEvent;
        private Thread _pollThread;
        private Thread _showListenerThread;

        private readonly object _stateLock = new object();
        private LimiterStatus _latestStatus;
        private MainForm _mainForm;
        private bool _exiting;
        private bool _disposed;
        private bool _isDarkTheme;

        private Icon _currentIcon;
        private IntPtr _currentIconHandle = IntPtr.Zero;
        private int _lastIconPercent = int.MinValue;
        private int _lastIconState = int.MinValue;

        public TrayApplicationContext(bool startMinimized)
        {
            _uiInvoker = new Control();
            IntPtr handle = _uiInvoker.Handle;
            if (handle == IntPtr.Zero)
            {
                throw new InvalidOperationException("UI dispatcher handle could not be created.");
            }

            _isDarkTheme = ThemeStorage.LoadIsDark();
            _stopEvent = new ManualResetEvent(false);
            _pollNowEvent = new AutoResetEvent(false);

            _menuOpenItem = new ToolStripMenuItem(Loc.T("TrayOpen"));
            _menuOpenItem.Font = new Font(_menuOpenItem.Font, FontStyle.Bold);
            _menuOpenItem.Click += OnOpenControlPanelClick;

            _menuToggleProtectionItem = new ToolStripMenuItem(Loc.F("TrayToggleProtection", 80));
            _menuToggleProtectionItem.Click += OnToggleProtectionClick;

            _menuToggleBypassItem = new ToolStripMenuItem(Loc.T("TrayTravelModeStart"));
            _menuToggleBypassItem.Click += OnToggleBypassClick;

            _menuExitItem = new ToolStripMenuItem(Loc.T("TrayExit"));
            _menuExitItem.Click += OnExitClick;

            _contextMenu = new ContextMenuStrip();
            _contextMenu.ShowImageMargin = true;
            _contextMenu.Items.Add(_menuOpenItem);
            _contextMenu.Items.Add(new ToolStripSeparator());
            _contextMenu.Items.Add(_menuToggleProtectionItem);
            _contextMenu.Items.Add(_menuToggleBypassItem);
            _contextMenu.Items.Add(new ToolStripSeparator());
            _contextMenu.Items.Add(_menuExitItem);

            ApplyTheme(_isDarkTheme);

            _notifyIcon = new NotifyIcon();
            _notifyIcon.ContextMenuStrip = _contextMenu;
            _notifyIcon.DoubleClick += OnNotifyIconDoubleClick;

            UpdateTrayVisuals(null);
            _notifyIcon.Visible = true;

            Loc.LanguageChanged += OnLanguageChanged;

            StartShowEventListener();
            StartBackgroundPolling();

            if (!startMinimized)
            {
                ShowMainForm();
            }
        }

        public bool IsDarkTheme
        {
            get { return _isDarkTheme; }
        }

        public void ApplyTheme(bool isDark)
        {
            _isDarkTheme = isDark;
            if (_contextMenu == null || _contextMenu.IsDisposed)
            {
                return;
            }

            ThemePalette palette = ThemePalette.For(isDark);
            _contextMenu.Renderer = new ThemedMenuRenderer(isDark);
            _contextMenu.BackColor = palette.CardBg;
            _contextMenu.ForeColor = palette.Text;
            _contextMenu.Invalidate();
        }

        public LimiterStatus GetLatestStatus()
        {
            lock (_stateLock)
            {
                return _latestStatus;
            }
        }

        public void RequestImmediateRefresh()
        {
            if (!_disposed)
            {
                try
                {
                    _pollNowEvent.Set();
                }
                catch
                {
                }
            }
        }

        public void PublishStatusFromForm(LimiterStatus status)
        {
            if (_disposed || status == null)
            {
                return;
            }

            lock (_stateLock)
            {
                _latestStatus = status;
            }

            UpdateUiWithStatus(status);
        }

        public void ShowMainForm()
        {
            if (_disposed || _exiting)
            {
                return;
            }

            if (_mainForm == null || _mainForm.IsDisposed)
            {
                _mainForm = new MainForm(this);
                LimiterStatus snapshot = GetLatestStatus();
                if (snapshot != null)
                {
                    _mainForm.ApplyStatus(snapshot);
                }
            }

            if (!_mainForm.Visible)
            {
                _mainForm.Show();
            }

            if (_mainForm.WindowState == FormWindowState.Minimized)
            {
                _mainForm.WindowState = FormWindowState.Normal;
            }

            _mainForm.Activate();
            _mainForm.BringToFront();
        }

        private void StartShowEventListener()
        {
            try
            {
                _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowWindowEventName);
            }
            catch
            {
                _showEvent = null;
                return;
            }

            _showListenerThread = new Thread(ShowEventLoop);
            _showListenerThread.IsBackground = true;
            _showListenerThread.Name = "VictusTrayShowListener";
            _showListenerThread.Start();
        }

        private void ShowEventLoop()
        {
            WaitHandle[] handles = new WaitHandle[] { _stopEvent, _showEvent };

            while (!_disposed)
            {
                try
                {
                    int index = WaitHandle.WaitAny(handles);
                    if (index == 0)
                    {
                        break;
                    }

                    if (index == 1 && !_disposed)
                    {
                        InvokeOnUiThread(new Action(ShowMainForm));
                    }
                }
                catch
                {
                    break;
                }
            }
        }

        private void StartBackgroundPolling()
        {
            _pollThread = new Thread(PollLoop);
            _pollThread.IsBackground = true;
            _pollThread.Name = "VictusTrayStatusPoller";
            _pollThread.Start();
        }

        private void PollLoop()
        {
            WaitHandle[] handles = new WaitHandle[] { _stopEvent, _pollNowEvent };

            while (!_disposed)
            {
                LimiterStatus status = FetchStatusSafe();
                if (_disposed)
                {
                    break;
                }

                lock (_stateLock)
                {
                    _latestStatus = status;
                }

                LimiterStatus captured = status;
                InvokeOnUiThread(new Action(delegate
                {
                    UpdateUiWithStatus(captured);
                }));

                try
                {
                    int signaled = WaitHandle.WaitAny(handles, PollIntervalMs);
                    if (signaled == 0)
                    {
                        break;
                    }
                }
                catch
                {
                    break;
                }
            }
        }

        private static LimiterStatus FetchStatusSafe()
        {
            try
            {
                IpcRequest request = new IpcRequest();
                request.Command = "status";
                IpcResponse response = IpcChannel.SendRequest(request, IpcTimeoutMs);
                if (response != null && response.Ok && response.Status != null)
                {
                    return response.Status;
                }
            }
            catch
            {
                // Service unreachable or pipe timeout.
            }

            LimiterStatus disconnected = new LimiterStatus();
            disconnected.ServiceRunning = false;
            return disconnected;
        }

        private void InvokeOnUiThread(Action action)
        {
            if (_disposed || _exiting || action == null)
            {
                return;
            }

            try
            {
                if (_uiInvoker.IsDisposed || !_uiInvoker.IsHandleCreated)
                {
                    return;
                }

                if (_uiInvoker.InvokeRequired)
                {
                    _uiInvoker.BeginInvoke(action);
                }
                else
                {
                    action();
                }
            }
            catch
            {
            }
        }

        private void OnLanguageChanged(object sender, EventArgs e)
        {
            InvokeOnUiThread(new Action(ApplyLocalization));
        }

        public void ApplyLocalization()
        {
            if (_disposed || _exiting)
            {
                return;
            }

            _menuOpenItem.Text = Loc.T("TrayOpen");
            _menuExitItem.Text = Loc.T("TrayExit");

            LimiterStatus snapshot = GetLatestStatus();
            UpdateContextMenuState(snapshot);
            UpdateTrayVisuals(snapshot);
        }

        private void UpdateUiWithStatus(LimiterStatus status)
        {
            if (_disposed || _exiting)
            {
                return;
            }

            UpdateTrayVisuals(status);
            UpdateContextMenuState(status);

            if (_mainForm != null && !_mainForm.IsDisposed)
            {
                _mainForm.ApplyStatus(status);
            }
        }

        private void UpdateContextMenuState(LimiterStatus status)
        {
            bool connected = status != null && status.ServiceRunning && status.Config != null;
            _menuToggleProtectionItem.Enabled = connected;
            _menuToggleBypassItem.Enabled = connected;

            if (connected)
            {
                LimiterConfig cfg = status.Config;
                _menuToggleProtectionItem.Checked = cfg.Enabled;
                _menuToggleProtectionItem.Text = Loc.F("TrayToggleProtection", cfg.StopThreshold);
                _menuToggleBypassItem.Checked = cfg.BypassOnceTo100;
                _menuToggleBypassItem.Text = cfg.BypassOnceTo100
                    ? Loc.T("TrayTravelModeCancel")
                    : Loc.T("TrayTravelModeStart");
            }
            else
            {
                _menuToggleProtectionItem.Checked = false;
                _menuToggleProtectionItem.Text = Loc.F("TrayToggleProtection", 80);
                _menuToggleBypassItem.Checked = false;
                _menuToggleBypassItem.Text = Loc.T("TrayTravelModeStart");
            }
        }

        private void UpdateTrayVisuals(LimiterStatus status)
        {
            int stateCode;
            int percentage = -1;
            string tooltip;

            bool serviceOk = status != null && status.ServiceRunning;
            if (!serviceOk)
            {
                stateCode = 0;
                tooltip = Loc.T("TooltipDisconnected");
            }
            else
            {
                BatterySnapshot bat = status.Battery;
                FirmwareReadback fw = status.Firmware;
                LimiterConfig cfg = status.Config;

                if (bat != null && bat.BatteryPresent)
                {
                    percentage = Clamp(bat.Percentage, 0, 100);
                }

                string pctText = percentage >= 0 ? Loc.FormatPercent(percentage) : "--";

                if (fw != null && fw.Supported && fw.RawModeByte == (byte)ChargeMode.Inhibit)
                {
                    stateCode = 1;
                    tooltip = Loc.F("TooltipSbis", pctText);
                }
                else if (fw != null && fw.Supported && fw.RawModeByte == (byte)ChargeMode.Hold)
                {
                    stateCode = 2;
                    tooltip = Loc.F("TooltipSbtc", pctText);
                }
                else if (cfg != null && cfg.BypassOnceTo100)
                {
                    stateCode = 3;
                    tooltip = Loc.F("TooltipTravel", pctText);
                }
                else if (cfg != null && cfg.Enabled)
                {
                    stateCode = 3;
                    tooltip = Loc.F("TooltipLimit", pctText, cfg.StopThreshold);
                }
                else
                {
                    stateCode = 3;
                    tooltip = Loc.F("TooltipNormal", pctText);
                }
            }

            SetTrayTooltip(tooltip);

            if (percentage != _lastIconPercent || stateCode != _lastIconState || _currentIcon == null)
            {
                _lastIconPercent = percentage;
                _lastIconState = stateCode;
                ApplyTrayIcon(percentage, stateCode);
            }
        }

        private void SetTrayTooltip(string text)
        {
            if (text == null)
            {
                text = string.Empty;
            }

            if (text.Length > 63)
            {
                text = text.Substring(0, 60) + "...";
            }

            _notifyIcon.Text = text;
        }

        private void ApplyTrayIcon(int percentage, int stateCode)
        {
            Color accentColor;
            Color secondaryAccent;
            bool showShield = false;

            if (stateCode == 0)
            {
                accentColor = Color.FromArgb(239, 68, 68);
                secondaryAccent = Color.FromArgb(185, 28, 28);
            }
            else if (stateCode == 1)
            {
                accentColor = Color.FromArgb(34, 197, 94);
                secondaryAccent = Color.FromArgb(0, 198, 255);
                showShield = true;
            }
            else if (stateCode == 2)
            {
                accentColor = Color.FromArgb(0, 198, 255);
                secondaryAccent = Color.FromArgb(14, 165, 233);
                showShield = true;
            }
            else
            {
                accentColor = Color.FromArgb(245, 158, 11);
                secondaryAccent = Color.FromArgb(217, 119, 6);
            }

            string label;
            if (stateCode == 0)
            {
                label = "!";
            }
            else if (percentage < 0)
            {
                label = "--";
            }
            else
            {
                label = percentage.ToString();
            }

            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Transparent);

                Rectangle bgRect = new Rectangle(1, 1, 29, 29);
                using (GraphicsPath bgPath = CreateRoundedRect(bgRect, 7))
                using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(15, 20, 30)))
                using (LinearGradientBrush borderBrush = new LinearGradientBrush(
                    bgRect, accentColor, secondaryAccent, LinearGradientMode.ForwardDiagonal))
                using (Pen borderPen = new Pen(borderBrush, 2.6f))
                {
                    g.FillPath(bgBrush, bgPath);
                    g.DrawPath(borderPen, bgPath);
                }

                if (showShield)
                {
                    using (SolidBrush dotBrush = new SolidBrush(Color.FromArgb(34, 197, 94)))
                    {
                        g.FillEllipse(dotBrush, 22, 3, 7, 7);
                    }
                }

                float fontSize = label.Length >= 3 ? 10.5f : (label.Length == 2 ? 13.0f : 15.0f);
                using (Font font = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel))
                using (SolidBrush textBrush = new SolidBrush(stateCode == 0 ? Color.FromArgb(254, 202, 202) : Color.FromArgb(244, 247, 252)))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    RectangleF textRect = new RectangleF(0f, 1f, 32f, 31f);
                    g.DrawString(label, font, textBrush, textRect, sf);
                }

                IntPtr newHandle = bmp.GetHicon();
                Icon newIcon = Icon.FromHandle(newHandle);

                Icon oldIcon = _currentIcon;
                IntPtr oldHandle = _currentIconHandle;

                _currentIcon = newIcon;
                _currentIconHandle = newHandle;
                _notifyIcon.Icon = newIcon;

                if (oldIcon != null)
                {
                    oldIcon.Dispose();
                }

                if (oldHandle != IntPtr.Zero)
                {
                    DestroyIcon(oldHandle);
                }
            }
        }

        private void OnNotifyIconDoubleClick(object sender, EventArgs e)
        {
            ShowMainForm();
        }

        private void OnOpenControlPanelClick(object sender, EventArgs e)
        {
            ShowMainForm();
        }

        private void OnToggleProtectionClick(object sender, EventArgs e)
        {
            LimiterStatus snapshot = GetLatestStatus();
            if (snapshot == null || !snapshot.ServiceRunning || snapshot.Config == null)
            {
                ShowBalloonWarning(Loc.T("BalloonServiceNotRunning"));
                return;
            }

            LimiterConfig updated = snapshot.Config.Clone();
            updated.Enabled = !updated.Enabled;

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    IpcRequest req = new IpcRequest();
                    req.Command = "set-config";
                    req.Config = updated;
                    IpcResponse resp = IpcChannel.SendRequest(req, 3000);
                    if (resp != null && resp.Ok && resp.Status != null)
                    {
                        LimiterStatus newStatus = resp.Status;
                        lock (_stateLock)
                        {
                            _latestStatus = newStatus;
                        }
                        InvokeOnUiThread(new Action(delegate
                        {
                            UpdateUiWithStatus(newStatus);
                        }));
                    }
                    else
                    {
                        string err = resp != null && !string.IsNullOrEmpty(resp.Error)
                            ? resp.Error
                            : Loc.T("BalloonConfigFailed");
                        InvokeOnUiThread(new Action(delegate
                        {
                            ShowBalloonWarning(err);
                        }));
                    }
                }
                catch
                {
                    InvokeOnUiThread(new Action(delegate
                    {
                        ShowBalloonWarning(Loc.T("BalloonIpcFailed"));
                    }));
                }
            });
        }

        private void OnToggleBypassClick(object sender, EventArgs e)
        {
            LimiterStatus snapshot = GetLatestStatus();
            if (snapshot == null || !snapshot.ServiceRunning || snapshot.Config == null)
            {
                ShowBalloonWarning(Loc.T("BalloonServiceNotRunning"));
                return;
            }

            bool targetBypass = !snapshot.Config.BypassOnceTo100;

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    IpcRequest req = new IpcRequest();
                    req.Command = "bypass";
                    req.BypassEnable = targetBypass;
                    IpcResponse resp = IpcChannel.SendRequest(req, 3000);
                    if (resp != null && resp.Ok && resp.Status != null)
                    {
                        LimiterStatus newStatus = resp.Status;
                        lock (_stateLock)
                        {
                            _latestStatus = newStatus;
                        }
                        InvokeOnUiThread(new Action(delegate
                        {
                            UpdateUiWithStatus(newStatus);
                        }));
                    }
                    else
                    {
                        string err = resp != null && !string.IsNullOrEmpty(resp.Error)
                            ? resp.Error
                            : Loc.T("BalloonTravelFailed");
                        InvokeOnUiThread(new Action(delegate
                        {
                            ShowBalloonWarning(err);
                        }));
                    }
                }
                catch
                {
                    InvokeOnUiThread(new Action(delegate
                    {
                        ShowBalloonWarning(Loc.T("BalloonIpcFailed"));
                    }));
                }
            });
        }

        private void ShowBalloonWarning(string message)
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                _notifyIcon.ShowBalloonTip(2500, Loc.T("BalloonTitle"), message, ToolTipIcon.Warning);
            }
            catch
            {
            }
        }

        private void OnExitClick(object sender, EventArgs e)
        {
            _exiting = true;

            if (_mainForm != null && !_mainForm.IsDisposed)
            {
                _mainForm.AllowClose();
                _mainForm.Close();
            }

            ExitThread();
        }

        protected override void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                _disposed = true;
                Loc.LanguageChanged -= OnLanguageChanged;

                try
                {
                    _stopEvent.Set();
                }
                catch
                {
                }

                if (disposing)
                {
                    if (_notifyIcon != null)
                    {
                        _notifyIcon.Visible = false;
                        _notifyIcon.Icon = null;
                        _notifyIcon.Dispose();
                    }

                    if (_contextMenu != null)
                    {
                        _contextMenu.Dispose();
                    }

                    if (_currentIcon != null)
                    {
                        _currentIcon.Dispose();
                        _currentIcon = null;
                    }

                    if (_currentIconHandle != IntPtr.Zero)
                    {
                        DestroyIcon(_currentIconHandle);
                        _currentIconHandle = IntPtr.Zero;
                    }

                    if (_mainForm != null && !_mainForm.IsDisposed)
                    {
                        _mainForm.AllowClose();
                        _mainForm.Dispose();
                    }

                    if (_showEvent != null)
                    {
                        _showEvent.Close();
                        _showEvent = null;
                    }

                    _pollNowEvent.Close();
                    _stopEvent.Close();
                    _uiInvoker.Dispose();
                }
                else if (_currentIconHandle != IntPtr.Zero)
                {
                    DestroyIcon(_currentIconHandle);
                    _currentIconHandle = IntPtr.Zero;
                }
            }

            base.Dispose(disposing);
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min)
            {
                return min;
            }
            if (value > max)
            {
                return max;
            }
            return value;
        }

        private static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = radius * 2;
            Rectangle arc = new Rectangle(bounds.Location, new Size(diameter, diameter));

            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();

            return path;
        }

        private sealed class ThemedColorTable : ProfessionalColorTable
        {
            private readonly bool _isDark;
            private readonly Color _bg;
            private readonly Color _hoverBg;
            private readonly Color _border;
            private readonly Color _accent;
            private readonly Color _separator;
            private readonly Color _checkBg;
            private readonly Color _checkSelectedBg;

            public ThemedColorTable(bool isDark)
            {
                _isDark = isDark;
                ThemePalette palette = ThemePalette.For(isDark);
                _bg = palette.CardBg;
                _hoverBg = isDark ? Color.FromArgb(37, 47, 66) : Color.FromArgb(226, 232, 240);
                _border = palette.CardBorder;
                _accent = palette.Accent;
                _separator = palette.CardBorder;
                _checkBg = isDark ? Color.FromArgb(16, 62, 78) : Color.FromArgb(224, 242, 254);
                _checkSelectedBg = isDark ? Color.FromArgb(18, 78, 98) : Color.FromArgb(186, 230, 253);
            }

            public override Color MenuItemSelected
            {
                get { return _hoverBg; }
            }

            public override Color MenuItemSelectedGradientBegin
            {
                get { return _hoverBg; }
            }

            public override Color MenuItemSelectedGradientEnd
            {
                get { return _hoverBg; }
            }

            public override Color MenuItemBorder
            {
                get { return _accent; }
            }

            public override Color MenuBorder
            {
                get { return _border; }
            }

            public override Color ToolStripDropDownBackground
            {
                get { return _bg; }
            }

            public override Color ImageMarginGradientBegin
            {
                get { return _bg; }
            }

            public override Color ImageMarginGradientMiddle
            {
                get { return _bg; }
            }

            public override Color ImageMarginGradientEnd
            {
                get { return _bg; }
            }

            public override Color SeparatorDark
            {
                get { return _separator; }
            }

            public override Color SeparatorLight
            {
                get { return _separator; }
            }

            public override Color CheckBackground
            {
                get { return _checkBg; }
            }

            public override Color CheckSelectedBackground
            {
                get { return _checkSelectedBg; }
            }
        }

        private sealed class ThemedMenuRenderer : ToolStripProfessionalRenderer
        {
            private readonly Color _textColor;
            private readonly Color _disabledColor;
            private readonly Color _checkBg;
            private readonly Color _checkBorder;
            private readonly Color _checkMark;

            public ThemedMenuRenderer(bool isDark)
                : base(new ThemedColorTable(isDark))
            {
                RoundedEdges = false;
                ThemePalette palette = ThemePalette.For(isDark);
                _textColor = palette.Text;
                _disabledColor = isDark ? Color.FromArgb(110, 122, 142) : Color.FromArgb(148, 163, 184);
                _checkBg = isDark ? Color.FromArgb(14, 58, 74) : Color.FromArgb(224, 242, 254);
                _checkBorder = palette.Accent;
                _checkMark = palette.Emerald;
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = e.Item.Enabled ? _textColor : _disabledColor;
                base.OnRenderItemText(e);
            }

            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
            {
                Rectangle rect = e.ImageRectangle;
                using (SolidBrush bg = new SolidBrush(_checkBg))
                using (Pen border = new Pen(_checkBorder, 1f))
                {
                    e.Graphics.FillRectangle(bg, rect);
                    e.Graphics.DrawRectangle(border, rect);
                }

                using (Pen checkPen = new Pen(_checkMark, 2f))
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    Point p1 = new Point(rect.Left + 4, rect.Top + rect.Height / 2);
                    Point p2 = new Point(rect.Left + rect.Width / 2 - 1, rect.Bottom - 4);
                    Point p3 = new Point(rect.Right - 4, rect.Top + 4);
                    e.Graphics.DrawLines(checkPen, new Point[] { p1, p2, p3 });
                }
            }
        }
    }
}
