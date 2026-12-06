using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using VictusBattery.Core;

namespace VictusBattery.TrayApp
{
    internal sealed class MainForm : Form
    {
        private const int DwmwaUseImmersiveDarkMode = 20;
        private const int DwmwaUseImmersiveDarkModeFallback = 19;

        private const int FeedbackToneMuted = 0;
        private const int FeedbackToneAmber = 1;
        private const int FeedbackToneEmerald = 2;
        private const int FeedbackToneRed = 3;
        private const int FeedbackToneAccent = 4;

        private const int CardWidth = 604;
        private const int OuterMargin = 16;
        private const int DefaultClientWidth = 636;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly TrayApplicationContext _context;
        private IntPtr _formIconHandle = IntPtr.Zero;
        private Icon _formIcon;
        private bool _allowClose;

        private bool _isDarkTheme;
        private string _paletteKey;
        private ThemeColors _palette;

        private bool _controlsInitialized;
        private bool _isDirty;
        private bool _suppressDirtyEvents;
        private bool _suppressLanguageEvents;
        private bool _suppressPaletteEvents;
        private bool _isSaving;
        private bool _isInstallingService;
        private int _feedbackTone;
        private string _lastFeedbackKey;
        private LimiterStatus _lastStatus;

        private int _barPercentage;
        private int _barThreshold = 80;
        private bool _barShowThreshold = true;
        private Color _barFillColor;

        private string _badgeText = string.Empty;
        private Color _badgeColor;

        private ToolTip _toolTip;

        // Header
        private BufferedPanel _headerPanel;
        private Label _lblTitle;
        private Label _lblSubtitle;
        private ModernDropdown _cmbPalette;
        private ModernDropdown _cmbLanguage;
        private ModernButton _btnThemeToggle;
        private BufferedPanel _badgePanel;

        // Card 1: Live Battery & Power
        private BufferedPanel _cardBattery;
        private Label _lblCard1Header;
        private Label _lblPercentage;
        private Label _lblPowerSummary;
        private BufferedPanel _batteryBar;
        private Label _lblStatusLine;
        private Label _lblVoltageTitle;
        private Label _lblVoltageValue;
        private Label _lblCapacityTitle;
        private Label _lblCapacityValue;
        private Label _lblFirmwareTitle;
        private Label _lblFirmwareValue;
        private Label _lblHealthTitle;
        private Label _lblHealthValue;

        // Contextual Info Banner
        private BufferedPanel _bannerPanel;
        private Label _lblBannerText;

        // Card 2: Limiter Settings
        private BufferedPanel _cardSettings;
        private Label _lblCard2Header;
        private ModernToggleSwitch _chkEnabled;
        private Label _lblPresetHeader;
        private ModernButton _btnPreset70;
        private ModernButton _btnPreset80;
        private ModernButton _btnPreset90;
        private Label _lblStopThreshold;
        private ModernStepper _numStopThreshold;
        private Label _lblStartThreshold;
        private ModernStepper _numStartThreshold;
        private Label _lblOffMode;
        private ModernDropdown _cmbOffMode;
        private Label _lblOffModeHint;
        private ModernButton _btnSaveConfig;
        private ModernButton _btnBypass;
        private Label _lblSettingsFeedback;

        // Card 3: Service & Shortcuts
        private BufferedPanel _cardService;
        private Label _lblCard3Header;
        private Label _lblServiceState;
        private Label _lblLastAction;
        private Label _lblUpdatedAt;
        private ModernButton _btnInstallService;
        private ModernButton _btnApplyNow;
        private ModernButton _btnHideToTray;

        public MainForm(TrayApplicationContext context)
            : this(context, false, false, null)
        {
        }

        private MainForm(TrayApplicationContext context, bool overrideTheme, bool isDarkOverride, string paletteOverride)
        {
            _context = context;
            _isDarkTheme = overrideTheme
                ? isDarkOverride
                : (_context != null ? _context.IsDarkTheme : ThemeStorage.LoadIsDark());
            _paletteKey = !string.IsNullOrEmpty(paletteOverride)
                ? ThemePalettes.NormalizePaletteKey(paletteOverride)
                : (_context != null ? _context.PaletteKey : ThemeStorage.LoadPalette());
            _palette = ThemePalettes.Get(_paletteKey, _isDarkTheme);
            _barFillColor = _palette.Accent;
            _badgeColor = _palette.MutedText;
            _badgeText = Loc.T("BadgeConnecting");

            InitializeUi();
            CreateFormIcon();
            ApplyLocalization();
            ApplyTheme(_isDarkTheme, _paletteKey);
            LayoutCards();

            Loc.LanguageChanged += OnLanguageChanged;
        }

        public static void CaptureScreenshot(string outputPath, bool isDark, string langCode)
        {
            CaptureScreenshot(outputPath, isDark, langCode, ThemeStorage.LoadPalette());
        }

        public static void CaptureScreenshot(string outputPath, bool isDark, string langCode, string paletteKey)
        {
            if (string.IsNullOrEmpty(outputPath))
            {
                throw new ArgumentException("Output PNG path is required.", "outputPath");
            }

            Loc.SetLanguage(langCode, false);
            string normalizedPalette = !string.IsNullOrEmpty(paletteKey)
                ? ThemePalettes.NormalizePaletteKey(paletteKey)
                : ThemeStorage.LoadPalette();

            LimiterStatus sample = new LimiterStatus();
            sample.ServiceRunning = true;
            sample.Battery = new BatterySnapshot();
            sample.Battery.BatteryPresent = true;
            sample.Battery.Percentage = 80;
            sample.Battery.PowerOnline = true;
            sample.Battery.Charging = false;
            sample.Battery.Discharging = false;
            sample.Battery.ChargeRateMw = 0;
            sample.Battery.DischargeRateMw = 0;
            sample.Battery.RemainingCapacityMwh = 66150;
            sample.Battery.FullChargedCapacityMwh = 82680;
            sample.Battery.DesignedCapacityMwh = 82680;
            sample.Battery.VoltageMv = 12610;
            sample.Battery.CycleCount = 12;

            sample.Firmware = new FirmwareReadback();
            sample.Firmware.Supported = true;
            sample.Firmware.ReturnCode = 0;
            sample.Firmware.Sign = "PASS";
            sample.Firmware.RawModeByte = 4;
            sample.Firmware.ModeName = "Inhibit (SBIS)";

            sample.Config = new LimiterConfig();
            sample.Config.Enabled = true;
            sample.Config.StopThreshold = 80;
            sample.Config.StartThreshold = 75;
            sample.Config.OffMode = "Inhibit";
            sample.Config.BypassOnceTo100 = false;

            sample.DesiredMode = "Inhibit";
            sample.LastActionMessage = "Battery 80% >= stop threshold 80%; enforcing Inhibit.";
            sample.UpdatedAtLocal = "2026-12-07 14:30:00";

            string fullPath = Path.GetFullPath(outputPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            using (MainForm form = new MainForm(null, true, isDark, normalizedPalette))
            {
                form.ShowInTaskbar = false;
                form.StartPosition = FormStartPosition.Manual;
                form.FormBorderStyle = FormBorderStyle.None;
                form.Location = new Point(-3000, -3000);
                form.CreateControl();
                form.Show();
                form.ApplyStatus(sample);
                form.PerformLayout();
                Application.DoEvents();
                form.Refresh();

                int width = form.ClientSize.Width;
                int height = form.ClientSize.Height;
                using (Bitmap bmp = new Bitmap(width, height))
                {
                    form.DrawToBitmap(bmp, new Rectangle(0, 0, width, height));
                    bmp.Save(fullPath, ImageFormat.Png);
                }

                form.AllowClose();
                form.Close();
            }
        }

        public void AllowClose()
        {
            _allowClose = true;
        }

        public void ApplyTheme(bool isDark)
        {
            ApplyTheme(isDark, _paletteKey);
        }

        public void ApplyTheme(bool isDark, string paletteKey)
        {
            _isDarkTheme = isDark;
            _paletteKey = ThemePalettes.NormalizePaletteKey(paletteKey);
            _palette = ThemePalettes.Get(_paletteKey, _isDarkTheme);

            SuspendLayout();

            this.BackColor = _palette.Bg;
            this.ForeColor = _palette.Text;
            ApplyWindowTitleBarTheme(isDark);

            // Header
            _headerPanel.BackColor = _palette.Bg;
            _lblTitle.ForeColor = _palette.Text;
            _lblSubtitle.ForeColor = _palette.MutedText;

            RefreshPaletteDropdownSwatches();
            _cmbPalette.Theme = _palette;
            _suppressPaletteEvents = true;
            try
            {
                int palIdx = ThemePalettes.GetPaletteIndex(_paletteKey);
                if (_cmbPalette.SelectedIndex != palIdx)
                {
                    _cmbPalette.SelectedIndex = palIdx;
                }
            }
            finally
            {
                _suppressPaletteEvents = false;
            }

            _cmbLanguage.Theme = _palette;

            _btnThemeToggle.Text = Loc.T(isDark ? "ThemeToLight" : "ThemeToDark");
            _btnThemeToggle.Theme = _palette;

            _badgePanel.BackColor = _palette.Bg;

            // Card 1
            _cardBattery.BackColor = _palette.CardBg;
            _lblCard1Header.ForeColor = _palette.Accent;
            _batteryBar.BackColor = _palette.CardBg;

            _lblVoltageTitle.ForeColor = _palette.MutedText;
            _lblVoltageValue.ForeColor = _palette.Text;
            _lblCapacityTitle.ForeColor = _palette.MutedText;
            _lblCapacityValue.ForeColor = _palette.Text;
            _lblFirmwareTitle.ForeColor = _palette.MutedText;
            _lblFirmwareValue.ForeColor = _palette.Text;
            _lblHealthTitle.ForeColor = _palette.MutedText;
            _lblHealthValue.ForeColor = _palette.Text;

            // Banner
            _bannerPanel.BackColor = _palette.BannerBg;
            _lblBannerText.ForeColor = _palette.BannerText;

            // Card 2
            _cardSettings.BackColor = _palette.CardBg;
            _lblCard2Header.ForeColor = _palette.Accent;
            _chkEnabled.Theme = _palette;

            _lblPresetHeader.ForeColor = _palette.MutedText;
            _btnPreset70.Theme = _palette;
            _btnPreset80.Theme = _palette;
            _btnPreset90.Theme = _palette;

            _lblStopThreshold.ForeColor = _palette.Text;
            _numStopThreshold.Theme = _palette;

            _lblStartThreshold.ForeColor = _palette.Text;
            _numStartThreshold.Theme = _palette;

            _lblOffMode.ForeColor = _palette.Text;
            _cmbOffMode.Theme = _palette;
            _lblOffModeHint.ForeColor = _palette.MutedText;

            _btnSaveConfig.Theme = _palette;
            _btnBypass.Theme = _palette;
            UpdatePresetButtonHighlights();
            ApplyFeedbackColor();

            // Card 3
            _cardService.BackColor = _palette.CardBg;
            _lblCard3Header.ForeColor = _palette.Accent;
            _lblLastAction.ForeColor = _palette.MutedText;
            _lblUpdatedAt.ForeColor = _palette.MutedText;

            _btnInstallService.Theme = _palette;
            _btnApplyNow.Theme = _palette;
            _btnHideToTray.Theme = _palette;

            LimiterStatus latest = _lastStatus != null
                ? _lastStatus
                : (_context != null ? _context.GetLatestStatus() : null);

            if (latest != null)
            {
                ApplyStatus(latest);
            }
            else
            {
                _badgeColor = _palette.MutedText;
                _barFillColor = _palette.Accent;
                _lblPercentage.ForeColor = _palette.Text;
                _lblPowerSummary.ForeColor = _palette.MutedText;
                _lblStatusLine.ForeColor = _palette.Accent;
                _lblServiceState.ForeColor = _palette.Text;
                _btnBypass.ButtonStyle = ModernButtonStyle.Secondary;
            }

            _badgePanel.Invalidate();
            _batteryBar.Invalidate();
            _cardBattery.Invalidate();
            _bannerPanel.Invalidate();
            _cardSettings.Invalidate();
            _cardService.Invalidate();

            ResumeLayout(false);
            PerformLayout();
        }

        public void ApplyLocalization()
        {
            if (IsDisposed)
            {
                return;
            }

            this.Text = Loc.T("AppTitle");
            _lblTitle.Text = Loc.T("AppTitle");
            _lblSubtitle.Text = Loc.T("AppSubtitle");

            _suppressLanguageEvents = true;
            try
            {
                int langIdx = Loc.GetLanguageIndex(Loc.CurrentLanguage);
                if (_cmbLanguage.SelectedIndex != langIdx)
                {
                    _cmbLanguage.SelectedIndex = langIdx;
                }
            }
            finally
            {
                _suppressLanguageEvents = false;
            }

            _btnThemeToggle.Text = Loc.T(_isDarkTheme ? "ThemeToLight" : "ThemeToDark");
            _toolTip.SetToolTip(_btnThemeToggle, Loc.T("ThemeTooltip"));
            _toolTip.SetToolTip(_cmbLanguage, Loc.T("LangTooltip"));
            _toolTip.SetToolTip(_cmbPalette, Loc.T("PaletteTooltip"));

            // Card 1
            _lblCard1Header.Text = Loc.T("Card1Header");
            _lblVoltageTitle.Text = Loc.T("CellVoltage");
            _lblCapacityTitle.Text = Loc.T("CellCapacity");
            _lblFirmwareTitle.Text = Loc.T("CellFirmware");
            _lblHealthTitle.Text = Loc.T("CellHealth");

            // Card 2
            _lblCard2Header.Text = Loc.T("Card2Header");
            _chkEnabled.Text = Loc.T("ChkEnabled");
            _toolTip.SetToolTip(_chkEnabled, Loc.T("ChkEnabledTooltip"));

            _lblPresetHeader.Text = Loc.T("PresetLabel");
            _btnPreset70.Text = Loc.T("Preset70");
            _btnPreset80.Text = Loc.T("Preset80");
            _btnPreset90.Text = Loc.T("Preset90");
            _toolTip.SetToolTip(_btnPreset70, Loc.T("Preset70Tooltip"));
            _toolTip.SetToolTip(_btnPreset80, Loc.T("Preset80Tooltip"));
            _toolTip.SetToolTip(_btnPreset90, Loc.T("Preset90Tooltip"));

            _lblStopThreshold.Text = Loc.T("StopThresholdLabel");
            _toolTip.SetToolTip(_lblStopThreshold, Loc.T("StopThresholdTooltip"));
            _toolTip.SetToolTip(_numStopThreshold, Loc.T("StopThresholdTooltip"));

            _lblStartThreshold.Text = Loc.T("StartThresholdLabel");
            _toolTip.SetToolTip(_lblStartThreshold, Loc.T("StartThresholdTooltip"));
            _toolTip.SetToolTip(_numStartThreshold, Loc.T("StartThresholdTooltip"));

            _lblOffMode.Text = Loc.T("OffModeLabel");
            _toolTip.SetToolTip(_lblOffMode, Loc.T("OffModeTooltip"));
            _toolTip.SetToolTip(_cmbOffMode, Loc.T("OffModeTooltip"));
            _lblOffModeHint.Text = Loc.T("OffModeHint");

            _suppressDirtyEvents = true;
            try
            {
                int prevOffIndex = _cmbOffMode.SelectedIndex;
                if (prevOffIndex < 0 || prevOffIndex > 2)
                {
                    prevOffIndex = 0;
                }
                _cmbOffMode.SetItems(
                    new string[]
                    {
                        Loc.T("OffModeItemInhibit"),
                        Loc.T("OffModeItemHold"),
                        Loc.T("OffModeItemAuto")
                    },
                    prevOffIndex);
            }
            finally
            {
                _suppressDirtyEvents = false;
            }

            _btnSaveConfig.Text = Loc.T("BtnSave");
            _toolTip.SetToolTip(_btnBypass, Loc.T("BtnTravelTooltip"));

            // Card 3
            _lblCard3Header.Text = Loc.T("Card3Header");
            _btnInstallService.Text = Loc.T("BtnInstallService");
            _btnApplyNow.Text = Loc.T("BtnApplyNow");
            _btnHideToTray.Text = Loc.T("BtnHideToTray");

            if (!string.IsNullOrEmpty(_lastFeedbackKey))
            {
                _lblSettingsFeedback.Text = Loc.T(_lastFeedbackKey);
            }

            LimiterStatus latest = _lastStatus != null
                ? _lastStatus
                : (_context != null ? _context.GetLatestStatus() : null);

            if (latest != null)
            {
                ApplyStatus(latest);
            }
            else
            {
                _badgeText = Loc.T("BadgeConnecting");
                _lblPowerSummary.Text = Loc.T("PowerWaiting");
                _lblStatusLine.Text = Loc.T("StatusChecking");
                _lblServiceState.Text = Loc.T("StatusChecking");
                _btnBypass.Text = Loc.T("BtnTravel");
                _badgePanel.Invalidate();
            }
        }

        public void ApplyStatus(LimiterStatus status)
        {
            if (IsDisposed)
            {
                return;
            }

            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(new Action<LimiterStatus>(ApplyStatus), new object[] { status });
                }
                catch
                {
                }
                return;
            }

            if (status == null)
            {
                status = new LimiterStatus();
                status.ServiceRunning = false;
            }

            _lastStatus = status;

            UpdateHeaderAndCard1(status);
            UpdateBanner(status);
            UpdateCard2(status);
            UpdateCard3(status);
            LayoutCards();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyWindowTitleBarTheme(_isDarkTheme);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowClose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }

            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Loc.LanguageChanged -= OnLanguageChanged;

                if (_toolTip != null)
                {
                    _toolTip.Dispose();
                    _toolTip = null;
                }

                if (_formIcon != null)
                {
                    this.Icon = null;
                    _formIcon.Dispose();
                    _formIcon = null;
                }
            }

            if (_formIconHandle != IntPtr.Zero)
            {
                DestroyIcon(_formIconHandle);
                _formIconHandle = IntPtr.Zero;
            }

            base.Dispose(disposing);
        }

        private void OnLanguageChanged(object sender, EventArgs e)
        {
            SafeUiInvoke(new Action(ApplyLocalization));
        }

        private void ApplyWindowTitleBarTheme(bool isDark)
        {
            if (!this.IsHandleCreated)
            {
                return;
            }

            try
            {
                int useDark = isDark ? 1 : 0;
                int hr = DwmSetWindowAttribute(this.Handle, DwmwaUseImmersiveDarkMode, ref useDark, sizeof(int));
                if (hr != 0)
                {
                    DwmSetWindowAttribute(this.Handle, DwmwaUseImmersiveDarkModeFallback, ref useDark, sizeof(int));
                }
            }
            catch
            {
                // Ignore on Windows builds that do not support immersive dark mode.
            }
        }

        private void InitializeUi()
        {
            SuspendLayout();

            this.Text = Loc.T("AppTitle");
            this.BackColor = _palette.Bg;
            this.ForeColor = _palette.Text;
            this.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.AutoScaleDimensions = new SizeF(96f, 96f);
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.ClientSize = new Size(DefaultClientWidth, 748);

            _toolTip = new ToolTip();
            _toolTip.AutoPopDelay = 12000;
            _toolTip.InitialDelay = 350;
            _toolTip.ReshowDelay = 150;
            _toolTip.ShowAlways = true;

            // Header
            _headerPanel = new BufferedPanel();
            _headerPanel.Location = new Point(OuterMargin, 12);
            _headerPanel.Size = new Size(CardWidth, 64);
            _headerPanel.BackColor = _palette.Bg;

            _lblTitle = new Label();
            _lblTitle.Text = Loc.T("AppTitle");
            _lblTitle.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);
            _lblTitle.ForeColor = _palette.Text;
            _lblTitle.Location = new Point(0, 1);
            _lblTitle.Size = new Size(350, 28);

            _lblSubtitle = new Label();
            _lblSubtitle.Text = Loc.T("AppSubtitle");
            _lblSubtitle.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            _lblSubtitle.ForeColor = _palette.MutedText;
            _lblSubtitle.AutoEllipsis = true;
            _lblSubtitle.Location = new Point(1, 35);
            _lblSubtitle.Size = new Size(316, 20);

            _badgePanel = new BufferedPanel();
            _badgePanel.Location = new Point(354, 0);
            _badgePanel.Size = new Size(250, 28);
            _badgePanel.BackColor = _palette.Bg;
            _badgePanel.Paint += OnStatusBadgePaint;

            _cmbPalette = new ModernDropdown();
            _cmbPalette.Theme = _palette;
            _cmbPalette.CornerRadius = 7;
            _cmbPalette.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            _cmbPalette.Location = new Point(322, 33);
            _cmbPalette.Size = new Size(108, 27);
            _cmbPalette.SetItems(ThemePalettes.PaletteShortNames, ThemePalettes.GetPaletteIndex(_paletteKey));
            RefreshPaletteDropdownSwatches();
            _cmbPalette.SelectedIndexChanged += OnPaletteDropdownChanged;

            _cmbLanguage = new ModernDropdown();
            _cmbLanguage.Theme = _palette;
            _cmbLanguage.CornerRadius = 7;
            _cmbLanguage.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            _cmbLanguage.Location = new Point(436, 33);
            _cmbLanguage.Size = new Size(58, 27);
            _cmbLanguage.SetItems(Loc.LanguageDisplayCodes, Loc.GetLanguageIndex(Loc.CurrentLanguage));
            _cmbLanguage.SelectedIndexChanged += OnLanguageComboChanged;

            _btnThemeToggle = new ModernButton();
            _btnThemeToggle.Theme = _palette;
            _btnThemeToggle.ButtonStyle = ModernButtonStyle.ThemeToggle;
            _btnThemeToggle.CornerRadius = 13;
            _btnThemeToggle.Text = Loc.T(_isDarkTheme ? "ThemeToLight" : "ThemeToDark");
            _btnThemeToggle.Font = new Font("Segoe UI", 8.0f, FontStyle.Bold);
            _btnThemeToggle.Location = new Point(500, 33);
            _btnThemeToggle.Size = new Size(104, 27);
            _btnThemeToggle.Click += OnThemeToggleClick;

            _headerPanel.Controls.Add(_lblTitle);
            _headerPanel.Controls.Add(_lblSubtitle);
            _headerPanel.Controls.Add(_badgePanel);
            _headerPanel.Controls.Add(_cmbPalette);
            _headerPanel.Controls.Add(_cmbLanguage);
            _headerPanel.Controls.Add(_btnThemeToggle);

            // Card 1: Live Battery & Power
            _cardBattery = CreateCardPanel(OuterMargin, 84, CardWidth, 206);
            _lblCard1Header = CreateSectionHeader(Loc.T("Card1Header"), 16, 12, 572);

            _lblPercentage = new Label();
            _lblPercentage.Text = "--%";
            _lblPercentage.Font = new Font("Segoe UI", 26f, FontStyle.Bold);
            _lblPercentage.ForeColor = _palette.Text;
            _lblPercentage.Location = new Point(14, 30);
            _lblPercentage.Size = new Size(140, 44);

            _lblPowerSummary = new Label();
            _lblPowerSummary.Text = Loc.T("PowerWaiting");
            _lblPowerSummary.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _lblPowerSummary.ForeColor = _palette.MutedText;
            _lblPowerSummary.TextAlign = ContentAlignment.MiddleRight;
            _lblPowerSummary.Location = new Point(160, 42);
            _lblPowerSummary.Size = new Size(428, 24);

            _batteryBar = new BufferedPanel();
            _batteryBar.Location = new Point(16, 78);
            _batteryBar.Size = new Size(572, 18);
            _batteryBar.BackColor = _palette.CardBg;
            _batteryBar.Paint += OnBatteryBarPaint;

            _lblStatusLine = new Label();
            _lblStatusLine.Text = Loc.T("StatusChecking");
            _lblStatusLine.Font = new Font("Segoe UI", 9.0f, FontStyle.Regular);
            _lblStatusLine.ForeColor = _palette.Accent;
            _lblStatusLine.Location = new Point(16, 102);
            _lblStatusLine.Size = new Size(572, 20);

            _lblVoltageTitle = CreateCellTitle(Loc.T("CellVoltage"), 16, 128);
            _lblVoltageValue = CreateCellValue("--", 16, 143, 278);

            _lblCapacityTitle = CreateCellTitle(Loc.T("CellCapacity"), 310, 128);
            _lblCapacityValue = CreateCellValue("--", 310, 143, 278);

            _lblFirmwareTitle = CreateCellTitle(Loc.T("CellFirmware"), 16, 166);
            _lblFirmwareValue = CreateCellValue("--", 16, 181, 278);

            _lblHealthTitle = CreateCellTitle(Loc.T("CellHealth"), 310, 166);
            _lblHealthValue = CreateCellValue("--", 310, 181, 278);

            _cardBattery.Controls.Add(_lblCard1Header);
            _cardBattery.Controls.Add(_lblPercentage);
            _cardBattery.Controls.Add(_lblPowerSummary);
            _cardBattery.Controls.Add(_batteryBar);
            _cardBattery.Controls.Add(_lblStatusLine);
            _cardBattery.Controls.Add(_lblVoltageTitle);
            _cardBattery.Controls.Add(_lblVoltageValue);
            _cardBattery.Controls.Add(_lblCapacityTitle);
            _cardBattery.Controls.Add(_lblCapacityValue);
            _cardBattery.Controls.Add(_lblFirmwareTitle);
            _cardBattery.Controls.Add(_lblFirmwareValue);
            _cardBattery.Controls.Add(_lblHealthTitle);
            _cardBattery.Controls.Add(_lblHealthValue);

            // Contextual Info Banner
            _bannerPanel = new BufferedPanel();
            _bannerPanel.Location = new Point(OuterMargin, 298);
            _bannerPanel.Size = new Size(CardWidth, 68);
            _bannerPanel.BackColor = _palette.BannerBg;
            _bannerPanel.Visible = false;
            _bannerPanel.Paint += OnBannerPaint;

            _lblBannerText = new Label();
            _lblBannerText.Location = new Point(14, 8);
            _lblBannerText.Size = new Size(576, 52);
            _lblBannerText.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            _lblBannerText.ForeColor = _palette.BannerText;
            _lblBannerText.Text = string.Empty;
            _bannerPanel.Controls.Add(_lblBannerText);

            // Card 2: Settings
            _cardSettings = CreateCardPanel(OuterMargin, 300, CardWidth, 312);
            _lblCard2Header = CreateSectionHeader(Loc.T("Card2Header"), 16, 12, 572);

            _chkEnabled = new ModernToggleSwitch();
            _chkEnabled.Theme = _palette;
            _chkEnabled.Text = Loc.T("ChkEnabled");
            _chkEnabled.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _chkEnabled.Location = new Point(16, 36);
            _chkEnabled.Size = new Size(572, 26);
            _chkEnabled.Checked = true;
            _chkEnabled.CheckedChanged += OnSettingInputChanged;

            _lblPresetHeader = new Label();
            _lblPresetHeader.Text = Loc.T("PresetLabel");
            _lblPresetHeader.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
            _lblPresetHeader.ForeColor = _palette.MutedText;
            _lblPresetHeader.Location = new Point(16, 70);
            _lblPresetHeader.Size = new Size(104, 22);

            _btnPreset70 = CreateModernButton(
                Loc.T("Preset70"),
                124, 66, 148, 28,
                ModernButtonStyle.Secondary);
            _btnPreset70.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            _btnPreset70.Click += OnPreset70Click;

            _btnPreset80 = CreateModernButton(
                Loc.T("Preset80"),
                280, 66, 152, 28,
                ModernButtonStyle.Secondary);
            _btnPreset80.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            _btnPreset80.Click += OnPreset80Click;

            _btnPreset90 = CreateModernButton(
                Loc.T("Preset90"),
                440, 66, 148, 28,
                ModernButtonStyle.Secondary);
            _btnPreset90.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            _btnPreset90.Click += OnPreset90Click;

            _lblStopThreshold = new Label();
            _lblStopThreshold.Text = Loc.T("StopThresholdLabel");
            _lblStopThreshold.ForeColor = _palette.Text;
            _lblStopThreshold.Location = new Point(16, 108);
            _lblStopThreshold.Size = new Size(436, 22);

            _numStopThreshold = new ModernStepper();
            _numStopThreshold.Theme = _palette;
            _numStopThreshold.Minimum = 50;
            _numStopThreshold.Maximum = 100;
            _numStopThreshold.Value = 80;
            _numStopThreshold.Location = new Point(464, 102);
            _numStopThreshold.Size = new Size(124, 32);
            _numStopThreshold.ValueChanged += OnSettingInputChanged;

            _lblStartThreshold = new Label();
            _lblStartThreshold.Text = Loc.T("StartThresholdLabel");
            _lblStartThreshold.ForeColor = _palette.Text;
            _lblStartThreshold.Location = new Point(16, 145);
            _lblStartThreshold.Size = new Size(436, 22);

            _numStartThreshold = new ModernStepper();
            _numStartThreshold.Theme = _palette;
            _numStartThreshold.Minimum = 20;
            _numStartThreshold.Maximum = 98;
            _numStartThreshold.Value = 75;
            _numStartThreshold.Location = new Point(464, 139);
            _numStartThreshold.Size = new Size(124, 32);
            _numStartThreshold.ValueChanged += OnSettingInputChanged;

            _lblOffMode = new Label();
            _lblOffMode.Text = Loc.T("OffModeLabel");
            _lblOffMode.ForeColor = _palette.Text;
            _lblOffMode.Location = new Point(16, 182);
            _lblOffMode.Size = new Size(272, 22);

            _cmbOffMode = new ModernDropdown();
            _cmbOffMode.Theme = _palette;
            _cmbOffMode.CornerRadius = 7;
            _cmbOffMode.Font = new Font("Segoe UI", 8.75f, FontStyle.Regular);
            _cmbOffMode.Location = new Point(294, 178);
            _cmbOffMode.Size = new Size(294, 30);
            _cmbOffMode.SetItems(
                new string[]
                {
                    Loc.T("OffModeItemInhibit"),
                    Loc.T("OffModeItemHold"),
                    Loc.T("OffModeItemAuto")
                },
                0);
            _cmbOffMode.SelectedIndexChanged += OnSettingInputChanged;

            _lblOffModeHint = new Label();
            _lblOffModeHint.Text = Loc.T("OffModeHint");
            _lblOffModeHint.Font = new Font("Segoe UI", 8.0f, FontStyle.Regular);
            _lblOffModeHint.ForeColor = _palette.MutedText;
            _lblOffModeHint.Location = new Point(16, 214);
            _lblOffModeHint.Size = new Size(572, 20);

            _btnSaveConfig = CreateModernButton(
                Loc.T("BtnSave"),
                16, 240, 278, 36,
                ModernButtonStyle.Primary);
            _btnSaveConfig.Font = new Font("Segoe UI", 9.25f, FontStyle.Bold);
            _btnSaveConfig.Click += OnSaveConfigClick;

            _btnBypass = CreateModernButton(
                Loc.T("BtnTravel"),
                310, 240, 278, 36,
                ModernButtonStyle.Secondary);
            _btnBypass.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
            _btnBypass.Click += OnBypassClick;

            _lblSettingsFeedback = new Label();
            _lblSettingsFeedback.Text = string.Empty;
            _lblSettingsFeedback.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            _lblSettingsFeedback.ForeColor = _palette.MutedText;
            _lblSettingsFeedback.Location = new Point(16, 283);
            _lblSettingsFeedback.Size = new Size(572, 20);

            _cardSettings.Controls.Add(_lblCard2Header);
            _cardSettings.Controls.Add(_chkEnabled);
            _cardSettings.Controls.Add(_lblPresetHeader);
            _cardSettings.Controls.Add(_btnPreset70);
            _cardSettings.Controls.Add(_btnPreset80);
            _cardSettings.Controls.Add(_btnPreset90);
            _cardSettings.Controls.Add(_lblStopThreshold);
            _cardSettings.Controls.Add(_numStopThreshold);
            _cardSettings.Controls.Add(_lblStartThreshold);
            _cardSettings.Controls.Add(_numStartThreshold);
            _cardSettings.Controls.Add(_lblOffMode);
            _cardSettings.Controls.Add(_cmbOffMode);
            _cardSettings.Controls.Add(_lblOffModeHint);
            _cardSettings.Controls.Add(_btnSaveConfig);
            _cardSettings.Controls.Add(_btnBypass);
            _cardSettings.Controls.Add(_lblSettingsFeedback);

            // Card 3: Service & Shortcuts
            _cardService = CreateCardPanel(OuterMargin, 622, CardWidth, 124);
            _lblCard3Header = CreateSectionHeader(Loc.T("Card3Header"), 16, 12, 572);

            _lblServiceState = new Label();
            _lblServiceState.UseMnemonic = false;
            _lblServiceState.Text = Loc.T("StatusChecking");
            _lblServiceState.Font = new Font("Segoe UI", 9.25f, FontStyle.Bold);
            _lblServiceState.ForeColor = _palette.Text;
            _lblServiceState.Location = new Point(16, 35);
            _lblServiceState.Size = new Size(572, 19);

            _lblLastAction = new Label();
            _lblLastAction.UseMnemonic = false;
            _lblLastAction.Text = string.Empty;
            _lblLastAction.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            _lblLastAction.ForeColor = _palette.MutedText;
            _lblLastAction.Location = new Point(16, 56);
            _lblLastAction.Size = new Size(380, 18);

            _lblUpdatedAt = new Label();
            _lblUpdatedAt.Text = string.Empty;
            _lblUpdatedAt.Font = new Font("Segoe UI", 8.25f, FontStyle.Regular);
            _lblUpdatedAt.ForeColor = _palette.MutedText;
            _lblUpdatedAt.TextAlign = ContentAlignment.MiddleRight;
            _lblUpdatedAt.Location = new Point(400, 56);
            _lblUpdatedAt.Size = new Size(188, 18);

            _btnInstallService = CreateModernButton(
                Loc.T("BtnInstallService"),
                16, 82, 356, 32,
                ModernButtonStyle.Danger);
            _btnInstallService.Font = new Font("Segoe UI", 9.0f, FontStyle.Bold);
            _btnInstallService.Visible = false;
            _btnInstallService.Click += OnInstallServiceClick;

            _btnApplyNow = CreateModernButton(
                Loc.T("BtnApplyNow"),
                16, 82, 210, 32,
                ModernButtonStyle.Secondary);
            _btnApplyNow.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
            _btnApplyNow.Click += OnApplyNowClick;

            _btnHideToTray = CreateModernButton(
                Loc.T("BtnHideToTray"),
                430, 82, 158, 32,
                ModernButtonStyle.Ghost);
            _btnHideToTray.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
            _btnHideToTray.Click += OnHideToTrayClick;

            _cardService.Controls.Add(_lblCard3Header);
            _cardService.Controls.Add(_lblServiceState);
            _cardService.Controls.Add(_lblLastAction);
            _cardService.Controls.Add(_lblUpdatedAt);
            _cardService.Controls.Add(_btnInstallService);
            _cardService.Controls.Add(_btnApplyNow);
            _cardService.Controls.Add(_btnHideToTray);

            this.Controls.Add(_headerPanel);
            this.Controls.Add(_cardBattery);
            this.Controls.Add(_bannerPanel);
            this.Controls.Add(_cardSettings);
            this.Controls.Add(_cardService);

            ResumeLayout(false);
            PerformLayout();
        }

        private BufferedPanel CreateCardPanel(int x, int y, int width, int height)
        {
            BufferedPanel panel = new BufferedPanel();
            panel.Location = new Point(x, y);
            panel.Size = new Size(width, height);
            panel.BackColor = _palette.CardBg;
            panel.Paint += OnCardPaint;
            return panel;
        }

        private Label CreateSectionHeader(string text, int x, int y, int width)
        {
            Label lbl = new Label();
            lbl.UseMnemonic = false;
            lbl.Text = text;
            lbl.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            lbl.ForeColor = _palette.Accent;
            lbl.Location = new Point(x, y);
            lbl.Size = new Size(width, 16);
            return lbl;
        }

        private Label CreateCellTitle(string text, int x, int y)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.Font = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            lbl.ForeColor = _palette.MutedText;
            lbl.Location = new Point(x, y);
            lbl.Size = new Size(265, 14);
            return lbl;
        }

        private Label CreateCellValue(string text, int x, int y, int width)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.Font = new Font("Segoe UI", 9.25f, FontStyle.Bold);
            lbl.ForeColor = _palette.Text;
            lbl.Location = new Point(x, y);
            lbl.Size = new Size(width, 19);
            return lbl;
        }

        private ModernButton CreateModernButton(
            string text, int x, int y, int width, int height, ModernButtonStyle style)
        {
            ModernButton btn = new ModernButton();
            btn.Theme = _palette;
            btn.ButtonStyle = style;
            btn.CornerRadius = 8;
            btn.Text = text;
            btn.Location = new Point(x, y);
            btn.Size = new Size(width, height);
            return btn;
        }

        private void RefreshPaletteDropdownSwatches()
        {
            if (_cmbPalette == null)
            {
                return;
            }

            _cmbPalette.ItemSwatchColors.Clear();
            string[] keys = ThemePalettes.PaletteKeys;
            for (int i = 0; i < keys.Length; i++)
            {
                ThemeColors tc = ThemePalettes.Get(keys[i], _isDarkTheme);
                _cmbPalette.ItemSwatchColors.Add(tc.Accent);
            }
            _cmbPalette.Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (this.WindowState == FormWindowState.Normal && this.Visible)
            {
                LayoutCards();
            }
        }

        private void LayoutCards()
        {
            if (_cardBattery == null || _cardSettings == null || _cardService == null || _bannerPanel == null)
            {
                return;
            }

            int margin = _cardBattery.Left;
            int gap = Math.Max(10, margin * 5 / 8);

            int nextY = _cardBattery.Bottom + gap;
            if (_bannerPanel.Visible)
            {
                _bannerPanel.Top = nextY;
                nextY = _bannerPanel.Bottom + gap;
            }

            _cardSettings.Top = nextY;
            _cardService.Top = _cardSettings.Bottom + gap;

            if (this.WindowState != FormWindowState.Normal)
            {
                return;
            }

            int desiredWidth = _cardBattery.Right + margin;
            int desiredHeight = _cardService.Bottom + margin;
            if (desiredWidth < 400)
            {
                desiredWidth = DefaultClientWidth;
            }

            if (this.ClientSize.Width != desiredWidth || this.ClientSize.Height != desiredHeight)
            {
                this.ClientSize = new Size(desiredWidth, desiredHeight);
            }
        }

        private void UpdateHeaderAndCard1(LimiterStatus status)
        {
            bool serviceOk = status.ServiceRunning;
            BatterySnapshot bat = status.Battery;
            FirmwareReadback fw = status.Firmware;
            LimiterConfig cfg = status.Config;

            if (!serviceOk)
            {
                _badgeText = Loc.T("BadgeDisconnected");
                _badgeColor = _palette.Red;
                _lblPercentage.Text = "--%";
                _lblPercentage.ForeColor = _palette.MutedText;
                _lblPowerSummary.Text = Loc.T("PowerOffline");
                _lblPowerSummary.ForeColor = _palette.Red;
                _lblStatusLine.Text = Loc.T("StatusOffline");
                _lblStatusLine.ForeColor = _palette.Red;

                _barPercentage = 0;
                _barShowThreshold = false;
                _barFillColor = _palette.Red;

                _lblVoltageValue.Text = "--";
                _lblCapacityValue.Text = "--";
                _lblFirmwareValue.Text = "--";
                _lblHealthValue.Text = "--";

                _badgePanel.Invalidate();
                _batteryBar.Invalidate();
                return;
            }

            bool isSbis = fw != null && fw.Supported && fw.RawModeByte == (byte)ChargeMode.Inhibit;
            bool isSbtc = fw != null && fw.Supported && fw.RawModeByte == (byte)ChargeMode.Hold;
            bool isBypass = cfg != null && cfg.BypassOnceTo100;

            if (isSbis)
            {
                _badgeText = Loc.T("BadgeSbis");
                _badgeColor = _palette.Emerald;
            }
            else if (isSbtc)
            {
                _badgeText = Loc.T("BadgeSbtc");
                _badgeColor = _palette.Accent;
            }
            else if (isBypass)
            {
                _badgeText = Loc.T("BadgeTravel");
                _badgeColor = _palette.Amber;
            }
            else
            {
                _badgeText = Loc.T("BadgeNormal");
                _badgeColor = _palette.Amber;
            }
            _badgePanel.Invalidate();

            if (bat == null || !bat.BatteryPresent)
            {
                _lblPercentage.Text = "--%";
                _lblPercentage.ForeColor = _palette.MutedText;
                _lblPowerSummary.Text = Loc.T("PowerNoBattery");
                _lblPowerSummary.ForeColor = _palette.Amber;
                _lblStatusLine.Text = Loc.T("StatusNoBattery");
                _lblStatusLine.ForeColor = _palette.MutedText;

                _barPercentage = 0;
                _barShowThreshold = false;
                _barFillColor = _palette.MutedText;
                _batteryBar.Invalidate();

                _lblVoltageValue.Text = "--";
                _lblCapacityValue.Text = "--";
                _lblFirmwareValue.Text = FormatFirmwareText(fw);
                _lblHealthValue.Text = "--";
                return;
            }

            int pct = Clamp(bat.Percentage, 0, 100);
            _lblPercentage.Text = Loc.FormatPercent(pct);
            _lblPercentage.ForeColor = isSbis ? _palette.Emerald : _palette.Text;

            _barPercentage = pct;
            _barThreshold = cfg != null ? Clamp(cfg.StopThreshold, 50, 100) : 80;
            _barShowThreshold = cfg != null && cfg.Enabled && !cfg.BypassOnceTo100;
            _barFillColor = isSbis ? _palette.Emerald : (bat.Charging ? _palette.Amber : _palette.Accent);
            _batteryBar.Invalidate();

            if (bat.PowerOnline)
            {
                _lblPowerSummary.Text = Loc.T("PowerAcConnected");
                _lblPowerSummary.ForeColor = isSbis ? _palette.Emerald : _palette.Accent;
            }
            else
            {
                _lblPowerSummary.Text = Loc.T("PowerOnBattery");
                _lblPowerSummary.ForeColor = _palette.Amber;
            }

            if (bat.PowerOnline && isSbis)
            {
                double chargeW = bat.ChargeRateMw / 1000.0;
                _lblStatusLine.Text = Loc.F("StatusSbis", chargeW);
                _lblStatusLine.ForeColor = _palette.Emerald;
            }
            else if (bat.PowerOnline && isSbtc)
            {
                double chargeW = bat.ChargeRateMw / 1000.0;
                _lblStatusLine.Text = Loc.F("StatusSbtc", chargeW);
                _lblStatusLine.ForeColor = _palette.Accent;
            }
            else if (bat.Charging)
            {
                double chargeW = bat.ChargeRateMw / 1000.0;
                _lblStatusLine.Text = Loc.F("StatusCharging", chargeW);
                _lblStatusLine.ForeColor = _palette.Amber;
            }
            else if (bat.Discharging || !bat.PowerOnline)
            {
                double dischargeW = bat.DischargeRateMw / 1000.0;
                _lblStatusLine.Text = Loc.F("StatusDischarging", dischargeW);
                _lblStatusLine.ForeColor = _palette.Text;
            }
            else
            {
                _lblStatusLine.Text = Loc.T("StatusAcIdle");
                _lblStatusLine.ForeColor = _palette.Accent;
            }

            _lblVoltageValue.Text = bat.VoltageMv > 0
                ? string.Format(CultureInfo.InvariantCulture, "{0:F2} V", bat.VoltageMv / 1000.0)
                : "--";

            if (bat.FullChargedCapacityMwh > 0)
            {
                _lblCapacityValue.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0:F1} / {1:F1} Wh",
                    bat.RemainingCapacityMwh / 1000.0,
                    bat.FullChargedCapacityMwh / 1000.0);
            }
            else
            {
                _lblCapacityValue.Text = "--";
            }

            _lblFirmwareValue.Text = FormatFirmwareText(fw);
            _lblHealthValue.Text = FormatHealthText(bat);
        }

        private void UpdateBanner(LimiterStatus status)
        {
            bool showBanner = status.ServiceRunning &&
                              status.Config != null &&
                              status.Config.Enabled &&
                              !status.Config.BypassOnceTo100 &&
                              status.Battery != null &&
                              status.Battery.BatteryPresent &&
                              status.Battery.Percentage > status.Config.StopThreshold;

            _bannerPanel.Visible = showBanner;
            if (showBanner)
            {
                int stopPct = status.Config.StopThreshold;
                _lblBannerText.Text = Loc.F("BannerAboveThreshold", stopPct);
            }
        }

        private void UpdateCard2(LimiterStatus status)
        {
            bool connected = status.ServiceRunning && status.Config != null;

            _chkEnabled.Enabled = connected && !_isSaving;
            _btnPreset70.Enabled = connected && !_isSaving;
            _btnPreset80.Enabled = connected && !_isSaving;
            _btnPreset90.Enabled = connected && !_isSaving;
            _numStopThreshold.Enabled = connected && !_isSaving;
            _numStartThreshold.Enabled = connected && !_isSaving;
            _cmbOffMode.Enabled = connected && !_isSaving;
            _btnSaveConfig.Enabled = connected && !_isSaving;
            _btnBypass.Enabled = connected && !_isSaving;

            if (!connected)
            {
                _btnBypass.Text = Loc.T("BtnTravel");
                _btnBypass.ButtonStyle = ModernButtonStyle.Secondary;
                UpdatePresetButtonHighlights();
                return;
            }

            LimiterConfig cfg = status.Config;

            if (cfg.BypassOnceTo100)
            {
                _btnBypass.Text = Loc.T("BtnTravelCancel");
                _btnBypass.ButtonStyle = ModernButtonStyle.WarningActive;
            }
            else
            {
                _btnBypass.Text = Loc.T("BtnTravel");
                _btnBypass.ButtonStyle = ModernButtonStyle.Secondary;
            }

            if (!_controlsInitialized || !_isDirty)
            {
                _suppressDirtyEvents = true;
                try
                {
                    _chkEnabled.Checked = cfg.Enabled;
                    _numStopThreshold.Value = Clamp(cfg.StopThreshold, (int)_numStopThreshold.Minimum, (int)_numStopThreshold.Maximum);
                    _numStartThreshold.Value = Clamp(cfg.StartThreshold, (int)_numStartThreshold.Minimum, (int)_numStartThreshold.Maximum);
                    _cmbOffMode.SelectedIndex = MapOffModeToIndex(cfg.OffMode);
                    _controlsInitialized = true;
                }
                finally
                {
                    _suppressDirtyEvents = false;
                }
            }

            UpdatePresetButtonHighlights();
        }

        private void UpdateCard3(LimiterStatus status)
        {
            if (!status.ServiceRunning)
            {
                _lblServiceState.Text = Loc.T("ServiceDisconnected");
                _lblServiceState.ForeColor = _palette.Red;
                _lblLastAction.Text = Loc.T("ServiceNotResponding");
                _lblUpdatedAt.Text = string.Empty;
                _btnInstallService.Visible = true;
                _btnInstallService.Enabled = !_isInstallingService;
                _btnApplyNow.Visible = false;
            }
            else
            {
                _lblServiceState.Text = Loc.T("ServiceActive");
                _lblServiceState.ForeColor = _palette.Emerald;
                _lblLastAction.Text = !string.IsNullOrEmpty(status.LastActionMessage)
                    ? status.LastActionMessage
                    : Loc.T("ServiceMonitoringActive");
                _lblUpdatedAt.Text = FormatUpdatedTime(status.UpdatedAtLocal);
                _btnInstallService.Visible = false;
                _btnApplyNow.Visible = true;
                _btnApplyNow.Enabled = !_isSaving;
            }
        }

        private void UpdatePresetButtonHighlights()
        {
            if (_numStopThreshold == null || _numStartThreshold == null)
            {
                return;
            }

            int stopVal = _numStopThreshold.Value;
            int startVal = _numStartThreshold.Value;

            if (_btnPreset70 != null)
            {
                _btnPreset70.IsActive = (stopVal == 70 && startVal == 65);
            }
            if (_btnPreset80 != null)
            {
                _btnPreset80.IsActive = (stopVal == 80 && startVal == 75);
            }
            if (_btnPreset90 != null)
            {
                _btnPreset90.IsActive = (stopVal == 90 && startVal == 85);
            }
        }

        private void SetFeedbackKey(string key, int tone)
        {
            _lastFeedbackKey = key;
            SetFeedback(Loc.T(key), tone);
        }

        private void SetFeedback(string text, int tone)
        {
            _feedbackTone = tone;
            _lblSettingsFeedback.Text = text != null ? text : string.Empty;
            ApplyFeedbackColor();
        }

        private void ApplyFeedbackColor()
        {
            if (_lblSettingsFeedback == null)
            {
                return;
            }

            if (_feedbackTone == FeedbackToneAmber)
            {
                _lblSettingsFeedback.ForeColor = _palette.Amber;
            }
            else if (_feedbackTone == FeedbackToneEmerald)
            {
                _lblSettingsFeedback.ForeColor = _palette.Emerald;
            }
            else if (_feedbackTone == FeedbackToneRed)
            {
                _lblSettingsFeedback.ForeColor = _palette.Red;
            }
            else if (_feedbackTone == FeedbackToneAccent)
            {
                _lblSettingsFeedback.ForeColor = _palette.Accent;
            }
            else
            {
                _lblSettingsFeedback.ForeColor = _palette.MutedText;
            }
        }

        private void OnLanguageComboChanged(object sender, EventArgs e)
        {
            if (_suppressLanguageEvents)
            {
                return;
            }

            string code = Loc.GetCodeByIndex(_cmbLanguage.SelectedIndex);
            Loc.SetLanguage(code, true);
        }

        private void OnPaletteDropdownChanged(object sender, EventArgs e)
        {
            if (_suppressPaletteEvents)
            {
                return;
            }

            string nextPalette = ThemePalettes.GetKeyByIndex(_cmbPalette.SelectedIndex);
            ThemeStorage.SavePalette(nextPalette);
            ApplyTheme(_isDarkTheme, nextPalette);
            if (_context != null)
            {
                _context.ApplyTheme(_isDarkTheme, nextPalette);
            }
        }

        private void OnThemeToggleClick(object sender, EventArgs e)
        {
            bool nextDark = !_isDarkTheme;
            ThemeStorage.SaveIsDark(nextDark);
            ApplyTheme(nextDark, _paletteKey);
            if (_context != null)
            {
                _context.ApplyTheme(nextDark, _paletteKey);
            }
        }

        private void OnPreset70Click(object sender, EventArgs e)
        {
            ApplyPreset(70, 65);
        }

        private void OnPreset80Click(object sender, EventArgs e)
        {
            ApplyPreset(80, 75);
        }

        private void OnPreset90Click(object sender, EventArgs e)
        {
            ApplyPreset(90, 85);
        }

        private void ApplyPreset(int stopValue, int startValue)
        {
            _suppressDirtyEvents = true;
            try
            {
                _numStopThreshold.Value = Clamp(stopValue, (int)_numStopThreshold.Minimum, (int)_numStopThreshold.Maximum);
                _numStartThreshold.Value = Clamp(startValue, (int)_numStartThreshold.Minimum, (int)_numStartThreshold.Maximum);
            }
            finally
            {
                _suppressDirtyEvents = false;
            }

            _isDirty = true;
            UpdatePresetButtonHighlights();
            SetFeedbackKey("FeedbackPresetSelected", FeedbackToneAmber);
        }

        private void OnSettingInputChanged(object sender, EventArgs e)
        {
            if (_suppressDirtyEvents)
            {
                return;
            }

            _isDirty = true;
            UpdatePresetButtonHighlights();
            SetFeedbackKey("FeedbackUnsaved", FeedbackToneAmber);
        }

        private void OnSaveConfigClick(object sender, EventArgs e)
        {
            int stopVal = (int)_numStopThreshold.Value;
            int startVal = (int)_numStartThreshold.Value;

            if (stopVal - startVal < 2)
            {
                SetFeedbackKey("FeedbackThresholdError", FeedbackToneRed);
                return;
            }

            LimiterConfig newConfig = new LimiterConfig();
            newConfig.Enabled = _chkEnabled.Checked;
            newConfig.StopThreshold = stopVal;
            newConfig.StartThreshold = startVal;
            newConfig.OffMode = MapIndexToOffMode(_cmbOffMode.SelectedIndex);

            LimiterStatus current = _context != null ? _context.GetLatestStatus() : _lastStatus;
            if (current != null && current.Config != null)
            {
                newConfig.BypassOnceTo100 = current.Config.BypassOnceTo100;
            }

            try
            {
                newConfig.ValidateOrThrow();
            }
            catch (Exception ex)
            {
                _lastFeedbackKey = null;
                SetFeedback(ex.Message, FeedbackToneRed);
                return;
            }

            _isSaving = true;
            _btnSaveConfig.Enabled = false;
            SetFeedbackKey("FeedbackApplying", FeedbackToneAccent);

            ThreadPool.QueueUserWorkItem(delegate
            {
                IpcResponse resp = null;
                string errorMessage = null;

                try
                {
                    IpcRequest req = new IpcRequest();
                    req.Command = "set-config";
                    req.Config = newConfig;
                    resp = IpcChannel.SendRequest(req, 3000);
                }
                catch (Exception ex)
                {
                    errorMessage = ex.Message;
                }

                SafeUiInvoke(delegate
                {
                    _isSaving = false;
                    _btnSaveConfig.Enabled = true;

                    if (resp != null && resp.Ok && resp.Status != null)
                    {
                        _isDirty = false;
                        SetFeedbackKey("FeedbackSaved", FeedbackToneEmerald);
                        if (_context != null)
                        {
                            _context.PublishStatusFromForm(resp.Status);
                        }
                        else
                        {
                            ApplyStatus(resp.Status);
                        }
                    }
                    else
                    {
                        if (resp != null && !string.IsNullOrEmpty(resp.Error))
                        {
                            _lastFeedbackKey = null;
                            SetFeedback(resp.Error, FeedbackToneRed);
                        }
                        else if (!string.IsNullOrEmpty(errorMessage))
                        {
                            _lastFeedbackKey = null;
                            SetFeedback(errorMessage, FeedbackToneRed);
                        }
                        else
                        {
                            SetFeedbackKey("FeedbackSendError", FeedbackToneRed);
                        }
                    }
                });
            });
        }

        private void OnBypassClick(object sender, EventArgs e)
        {
            LimiterStatus current = _context != null ? _context.GetLatestStatus() : _lastStatus;
            if (current == null || !current.ServiceRunning || current.Config == null)
            {
                return;
            }

            bool targetBypass = !current.Config.BypassOnceTo100;
            _isSaving = true;
            _btnBypass.Enabled = false;
            SetFeedbackKey(
                targetBypass ? "FeedbackTravelEnabling" : "FeedbackTravelCanceling",
                FeedbackToneAccent);

            ThreadPool.QueueUserWorkItem(delegate
            {
                IpcResponse resp = null;
                string errorMessage = null;

                try
                {
                    IpcRequest req = new IpcRequest();
                    req.Command = "bypass";
                    req.BypassEnable = targetBypass;
                    resp = IpcChannel.SendRequest(req, 3000);
                }
                catch (Exception ex)
                {
                    errorMessage = ex.Message;
                }

                SafeUiInvoke(delegate
                {
                    _isSaving = false;
                    _btnBypass.Enabled = true;

                    if (resp != null && resp.Ok && resp.Status != null)
                    {
                        SetFeedbackKey(
                            targetBypass ? "FeedbackTravelEnabled" : "FeedbackTravelDisabled",
                            FeedbackToneEmerald);
                        if (_context != null)
                        {
                            _context.PublishStatusFromForm(resp.Status);
                        }
                        else
                        {
                            ApplyStatus(resp.Status);
                        }
                    }
                    else
                    {
                        if (resp != null && !string.IsNullOrEmpty(resp.Error))
                        {
                            _lastFeedbackKey = null;
                            SetFeedback(resp.Error, FeedbackToneRed);
                        }
                        else if (!string.IsNullOrEmpty(errorMessage))
                        {
                            _lastFeedbackKey = null;
                            SetFeedback(errorMessage, FeedbackToneRed);
                        }
                        else
                        {
                            SetFeedbackKey("FeedbackOpFailed", FeedbackToneRed);
                        }
                    }
                });
            });
        }

        private void OnApplyNowClick(object sender, EventArgs e)
        {
            _isSaving = true;
            _btnApplyNow.Enabled = false;
            SetFeedbackKey("FeedbackReapplying", FeedbackToneAccent);

            ThreadPool.QueueUserWorkItem(delegate
            {
                IpcResponse resp = null;
                string errorMessage = null;

                try
                {
                    IpcRequest req = new IpcRequest();
                    req.Command = "apply-now";
                    resp = IpcChannel.SendRequest(req, 3000);
                }
                catch (Exception ex)
                {
                    errorMessage = ex.Message;
                }

                SafeUiInvoke(delegate
                {
                    _isSaving = false;
                    _btnApplyNow.Enabled = true;

                    if (resp != null && resp.Ok && resp.Status != null)
                    {
                        SetFeedbackKey("FeedbackReapplied", FeedbackToneEmerald);
                        if (_context != null)
                        {
                            _context.PublishStatusFromForm(resp.Status);
                        }
                        else
                        {
                            ApplyStatus(resp.Status);
                        }
                    }
                    else
                    {
                        if (resp != null && !string.IsNullOrEmpty(resp.Error))
                        {
                            _lastFeedbackKey = null;
                            SetFeedback(resp.Error, FeedbackToneRed);
                        }
                        else if (!string.IsNullOrEmpty(errorMessage))
                        {
                            _lastFeedbackKey = null;
                            SetFeedback(errorMessage, FeedbackToneRed);
                        }
                        else
                        {
                            SetFeedbackKey("FeedbackCmdFailed", FeedbackToneRed);
                        }
                    }
                });
            });
        }

        private void OnInstallServiceClick(object sender, EventArgs e)
        {
            string serviceExe = ResolveServiceExecutablePath();
            if (serviceExe == null)
            {
                _lblServiceState.Text = Loc.T("ServiceExeMissing");
                _lblServiceState.ForeColor = _palette.Red;
                _lblLastAction.Text = Loc.F("ExpectedLocation", ConfigAndStateStore.InstallDir);
                return;
            }

            _isInstallingService = true;
            _btnInstallService.Enabled = false;
            _lblServiceState.Text = Loc.T("ServiceInstalling");
            _lblServiceState.ForeColor = _palette.Amber;

            ThreadPool.QueueUserWorkItem(delegate
            {
                string failure = null;
                int exitCode = -1;

                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = serviceExe;
                    psi.Arguments = "install-and-verify";
                    psi.Verb = "runas";
                    psi.UseShellExecute = true;

                    using (Process proc = Process.Start(psi))
                    {
                        if (proc != null)
                        {
                            proc.WaitForExit();
                            exitCode = proc.ExitCode;
                        }
                    }
                }
                catch (Win32Exception wex)
                {
                    if (wex.NativeErrorCode == 1223)
                    {
                        failure = Loc.T("AdminCancelled");
                    }
                    else
                    {
                        failure = wex.Message;
                    }
                }
                catch (Exception ex)
                {
                    failure = ex.Message;
                }

                SafeUiInvoke(delegate
                {
                    _isInstallingService = false;
                    _btnInstallService.Enabled = true;

                    if (failure != null)
                    {
                        _lblServiceState.Text = Loc.T("ServiceInstallFailed");
                        _lblServiceState.ForeColor = _palette.Red;
                        _lblLastAction.Text = failure;
                    }
                    else if (exitCode != 0)
                    {
                        _lblServiceState.Text = Loc.F("ServiceInstallExitCode", exitCode);
                        _lblServiceState.ForeColor = _palette.Amber;
                    }
                    else
                    {
                        _lblServiceState.Text = Loc.T("ServiceInstalledWaiting");
                        _lblServiceState.ForeColor = _palette.Accent;
                    }

                    if (_context != null)
                    {
                        _context.RequestImmediateRefresh();
                    }
                });
            });
        }

        private void OnHideToTrayClick(object sender, EventArgs e)
        {
            Hide();
        }

        private void SafeUiInvoke(Action action)
        {
            if (IsDisposed || action == null)
            {
                return;
            }

            try
            {
                if (InvokeRequired)
                {
                    BeginInvoke(action);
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

        private static string ResolveServiceExecutablePath()
        {
            string[] candidates = new string[]
            {
                Path.Combine(Application.StartupPath, "VictusBatteryService.exe"),
                Path.Combine(ConfigAndStateStore.InstallDir, "VictusBatteryService.exe"),
                Path.Combine(Application.StartupPath, "VictusPilService.exe"),
                Path.Combine(ConfigAndStateStore.InstallDir, "VictusPilService.exe")
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i]))
                {
                    return candidates[i];
                }
            }

            return null;
        }

        private static string FormatUpdatedTime(string updatedAtLocal)
        {
            if (string.IsNullOrEmpty(updatedAtLocal))
            {
                return string.Empty;
            }

            string trimmed = updatedAtLocal.Trim();
            DateTime parsed;
            if (DateTime.TryParseExact(
                trimmed,
                "yyyy-MM-dd HH:mm:ss",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out parsed))
            {
                return Loc.F("LastCheckFormat", parsed.ToString("HH:mm:ss", CultureInfo.InvariantCulture));
            }

            if (DateTime.TryParse(trimmed, CultureInfo.CurrentCulture, DateTimeStyles.None, out parsed))
            {
                return Loc.F("LastCheckFormat", parsed.ToString("HH:mm:ss", CultureInfo.InvariantCulture));
            }

            int spaceIndex = trimmed.LastIndexOf(' ');
            if (spaceIndex >= 0 && spaceIndex + 1 < trimmed.Length)
            {
                return Loc.F("LastCheckFormat", trimmed.Substring(spaceIndex + 1));
            }

            return Loc.F("LastCheckFormat", trimmed);
        }

        private static string FormatFirmwareText(FirmwareReadback fw)
        {
            if (fw == null || !fw.Supported)
            {
                return Loc.T("FwUnsupported");
            }

            if (fw.RawModeByte == (byte)ChargeMode.Inhibit)
            {
                return Loc.T("FwSbis");
            }

            if (fw.RawModeByte == (byte)ChargeMode.Hold)
            {
                return Loc.T("FwSbtc");
            }

            if (fw.RawModeByte == (byte)ChargeMode.Auto)
            {
                return Loc.T("FwAuto");
            }

            string name = !string.IsNullOrEmpty(fw.ModeName) ? fw.ModeName : fw.Sign;
            return string.Format("{0} ({1})", name, fw.RawModeByte);
        }

        private static string FormatHealthText(BatterySnapshot bat)
        {
            string healthPart = "--";
            if (bat.DesignedCapacityMwh > 0 && bat.FullChargedCapacityMwh > 0)
            {
                double healthPct = (bat.FullChargedCapacityMwh * 100.0) / bat.DesignedCapacityMwh;
                if (healthPct > 100.0)
                {
                    healthPct = 100.0;
                }
                healthPart = Loc.F("HealthFormat", healthPct);
            }

            if (bat.CycleCount > 0)
            {
                return Loc.F("CyclesHealthFormat", bat.CycleCount, healthPart);
            }

            return healthPart;
        }

        private static int MapOffModeToIndex(string offMode)
        {
            if (string.IsNullOrEmpty(offMode))
            {
                return 0;
            }

            string normalized = offMode.Trim().ToLowerInvariant();
            if (normalized == "hold" || normalized == "sbtc")
            {
                return 1;
            }

            if (normalized == "auto" || normalized == "normal")
            {
                return 2;
            }

            return 0;
        }

        private static string MapIndexToOffMode(int index)
        {
            if (index == 1)
            {
                return "Hold";
            }

            if (index == 2)
            {
                return "Auto";
            }

            return "Inhibit";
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

        private void CreateFormIcon()
        {
            try
            {
                using (Bitmap bmp = new Bitmap(32, 32))
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    g.Clear(Color.Transparent);

                    Rectangle rect = new Rectangle(1, 1, 29, 29);
                    using (GraphicsPath path = CreateRoundedRect(rect, 7))
                    using (SolidBrush bg = new SolidBrush(Color.FromArgb(15, 20, 30)))
                    using (LinearGradientBrush grad = new LinearGradientBrush(
                        rect, Color.FromArgb(34, 197, 94), Color.FromArgb(0, 198, 255), LinearGradientMode.ForwardDiagonal))
                    using (Pen pen = new Pen(grad, 2.5f))
                    {
                        g.FillPath(bg, path);
                        g.DrawPath(pen, path);
                    }

                    using (Font f = new Font("Segoe UI", 14f, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(241, 245, 249)))
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        g.DrawString("V", f, b, new RectangleF(0f, 1f, 32f, 31f), sf);
                    }

                    _formIconHandle = bmp.GetHicon();
                    _formIcon = Icon.FromHandle(_formIconHandle);
                    this.Icon = _formIcon;
                }
            }
            catch
            {
            }
        }

        private void OnCardPaint(object sender, PaintEventArgs e)
        {
            Panel panel = sender as Panel;
            if (panel == null)
            {
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0.5f, 0.5f, panel.Width - 1.5f, panel.Height - 1.5f);
            using (GraphicsPath path = CreateRoundedRect(rect, 10f))
            using (Pen borderPen = new Pen(_palette.CardBorder, 1f))
            {
                e.Graphics.DrawPath(borderPen, path);
            }
        }

        private void OnBannerPaint(object sender, PaintEventArgs e)
        {
            Panel panel = sender as Panel;
            if (panel == null)
            {
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0.5f, 0.5f, panel.Width - 1.5f, panel.Height - 1.5f);
            using (GraphicsPath path = CreateRoundedRect(rect, 8f))
            using (Pen borderPen = new Pen(_palette.BannerBorder, 1f))
            {
                Region prevClip = e.Graphics.Clip;
                e.Graphics.SetClip(path, CombineMode.Intersect);
                using (SolidBrush accentBar = new SolidBrush(_palette.Accent))
                {
                    e.Graphics.FillRectangle(accentBar, 0, 0, 4, panel.Height);
                }
                e.Graphics.Clip = prevClip;
                e.Graphics.DrawPath(borderPen, path);
            }
        }

        private void OnStatusBadgePaint(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            string text = _badgeText != null ? _badgeText : string.Empty;
            using (Font f = new Font("Segoe UI", 8.0f, FontStyle.Bold))
            {
                SizeF measured = e.Graphics.MeasureString(text, f);
                int pillWidth = (int)Math.Ceiling(measured.Width) + 34;
                if (pillWidth < 110)
                {
                    pillWidth = 110;
                }
                if (pillWidth > _badgePanel.Width - 2)
                {
                    pillWidth = _badgePanel.Width - 2;
                }

                int pillX = _badgePanel.Width - pillWidth - 1;
                RectangleF glowOuter = new RectangleF(pillX - 1f, 0.5f, pillWidth + 2f, _badgePanel.Height - 2f);
                RectangleF rect = new RectangleF(pillX, 1.5f, pillWidth, _badgePanel.Height - 4f);

                int fillAlpha = _isDarkTheme ? 34 : 24;
                Color glowColor = Color.FromArgb(_isDarkTheme ? 48 : 30, _badgeColor.R, _badgeColor.G, _badgeColor.B);
                Color fillColor = Color.FromArgb(fillAlpha, _badgeColor.R, _badgeColor.G, _badgeColor.B);
                Color borderColor = Color.FromArgb(165, _badgeColor.R, _badgeColor.G, _badgeColor.B);

                using (GraphicsPath glowPath = CreateRoundedRect(glowOuter, 13))
                using (Pen glowPen = new Pen(glowColor, 2.2f))
                {
                    e.Graphics.DrawPath(glowPen, glowPath);
                }

                using (GraphicsPath path = CreateRoundedRect(rect, 12))
                using (SolidBrush fill = new SolidBrush(fillColor))
                using (Pen border = new Pen(borderColor, 1.1f))
                {
                    e.Graphics.FillPath(fill, path);
                    e.Graphics.DrawPath(border, path);
                }

                float dotCenterY = rect.Y + (rect.Height / 2.0f);
                float dotCenterX = rect.X + 14.0f;
                using (SolidBrush dotGlow = new SolidBrush(Color.FromArgb(65, _badgeColor.R, _badgeColor.G, _badgeColor.B)))
                using (SolidBrush dot = new SolidBrush(_badgeColor))
                {
                    e.Graphics.FillEllipse(dotGlow, dotCenterX - 6.5f, dotCenterY - 6.5f, 13f, 13f);
                    e.Graphics.FillEllipse(dot, dotCenterX - 3.7f, dotCenterY - 3.7f, 7.4f, 7.4f);
                }

                using (SolidBrush textBrush = new SolidBrush(_badgeColor))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Near;
                    sf.LineAlignment = StringAlignment.Center;
                    sf.FormatFlags = StringFormatFlags.NoWrap;
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    sf.HotkeyPrefix = HotkeyPrefix.None;
                    RectangleF textRect = new RectangleF(rect.X + 24f, rect.Y, Math.Max(1f, rect.Width - 30f), rect.Height);
                    e.Graphics.DrawString(text, f, textBrush, textRect, sf);
                }
            }
        }

        private void OnBatteryBarPaint(object sender, PaintEventArgs e)
        {
            int width = _batteryBar.Width;
            int height = _batteryBar.Height;
            if (width <= 4 || height <= 4)
            {
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF trackRect = new RectangleF(0.5f, 3.0f, width - 1.5f, height - 6.0f);
            float radius = (trackRect.Height) / 2.0f;
            using (GraphicsPath trackPath = CreateRoundedRect(trackRect, radius))
            using (SolidBrush trackBrush = new SolidBrush(_palette.InputBg))
            using (Pen trackBorder = new Pen(_palette.CardBorder, 1.0f))
            {
                e.Graphics.FillPath(trackBrush, trackPath);
                e.Graphics.DrawPath(trackBorder, trackPath);
            }

            if (_barPercentage > 0)
            {
                float fillWidth = (float)Math.Round(((width - 3.0f) * _barPercentage) / 100.0);
                if (fillWidth < 10.0f)
                {
                    fillWidth = 10.0f;
                }

                RectangleF fillRect = new RectangleF(1.5f, 4.0f, fillWidth, height - 8.0f);
                float fillRadius = fillRect.Height / 2.0f;
                Color secondary;
                if (_barFillColor == _palette.Emerald)
                {
                    secondary = (_palette.AccentSecondary.R > _palette.AccentSecondary.G + 40)
                        ? ThemePalettes.Blend(_palette.Emerald, Color.FromArgb(0, 215, 185), 0.5)
                        : _palette.AccentSecondary;
                }
                else if (_barFillColor == _palette.Accent)
                {
                    secondary = _palette.AccentSecondary;
                }
                else
                {
                    secondary = ThemePalettes.Blend(_barFillColor, Color.White, 0.24);
                }

                using (GraphicsPath fillPath = CreateRoundedRect(fillRect, fillRadius))
                using (LinearGradientBrush fillBrush = new LinearGradientBrush(
                    fillRect, _barFillColor, secondary, LinearGradientMode.Horizontal))
                {
                    e.Graphics.FillPath(fillBrush, fillPath);
                }

                // Subtle top specular highlight on the fill bar
                if (fillWidth > 14f)
                {
                    using (Pen highlightPen = new Pen(Color.FromArgb(_isDarkTheme ? 55 : 85, 255, 255, 255), 1.0f))
                    {
                        e.Graphics.DrawLine(
                            highlightPen,
                            fillRect.X + fillRadius,
                            fillRect.Y + 1.2f,
                            fillRect.Right - fillRadius,
                            fillRect.Y + 1.2f);
                    }
                }
            }

            if (_barShowThreshold)
            {
                float markerX = (float)Math.Round(((width - 4.0f) * _barThreshold) / 100.0) + 1.5f;
                if (markerX >= width - 3.0f)
                {
                    markerX = width - 3.5f;
                }

                using (Pen markerGlow = new Pen(Color.FromArgb(65, _palette.Accent.R, _palette.Accent.G, _palette.Accent.B), 4.0f))
                using (Pen markerPen = new Pen(_palette.MarkerColor, 2.0f))
                {
                    markerGlow.StartCap = LineCap.Round;
                    markerGlow.EndCap = LineCap.Round;
                    markerPen.StartCap = LineCap.Round;
                    markerPen.EndCap = LineCap.Round;
                    e.Graphics.DrawLine(markerGlow, markerX, 1.0f, markerX, height - 1.5f);
                    e.Graphics.DrawLine(markerPen, markerX, 1.0f, markerX, height - 1.5f);
                }
            }
        }

        private static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
        {
            return ModernGraphics.CreateRoundedRect(bounds, radius);
        }

        private static GraphicsPath CreateRoundedRect(RectangleF bounds, float radius)
        {
            return ModernGraphics.CreateRoundedRect(bounds, radius);
        }

        private sealed class BufferedPanel : Panel
        {
            public BufferedPanel()
            {
                this.DoubleBuffered = true;
                this.ResizeRedraw = true;
            }
        }
    }
}
