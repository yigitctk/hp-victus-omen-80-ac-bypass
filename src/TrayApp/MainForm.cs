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
        private ThemePalette _palette;
        private bool _themeButtonHovered;

        private bool _controlsInitialized;
        private bool _isDirty;
        private bool _suppressDirtyEvents;
        private bool _suppressLanguageEvents;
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
        private ComboBox _cmbLanguage;
        private Button _btnThemeToggle;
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
        private CheckBox _chkEnabled;
        private Label _lblPresetHeader;
        private Button _btnPreset70;
        private Button _btnPreset80;
        private Button _btnPreset90;
        private Label _lblStopThreshold;
        private NumericUpDown _numStopThreshold;
        private Label _lblStartThreshold;
        private NumericUpDown _numStartThreshold;
        private Label _lblOffMode;
        private ComboBox _cmbOffMode;
        private Label _lblOffModeHint;
        private Button _btnSaveConfig;
        private Button _btnBypass;
        private Label _lblSettingsFeedback;

        // Card 3: Service & Shortcuts
        private BufferedPanel _cardService;
        private Label _lblCard3Header;
        private Label _lblServiceState;
        private Label _lblLastAction;
        private Label _lblUpdatedAt;
        private Button _btnInstallService;
        private Button _btnApplyNow;
        private Button _btnHideToTray;

        public MainForm(TrayApplicationContext context)
            : this(context, false, false)
        {
        }

        private MainForm(TrayApplicationContext context, bool overrideTheme, bool isDarkOverride)
        {
            _context = context;
            _isDarkTheme = overrideTheme
                ? isDarkOverride
                : (_context != null ? _context.IsDarkTheme : ThemeStorage.LoadIsDark());
            _palette = ThemePalette.For(_isDarkTheme);
            _barFillColor = _palette.Accent;
            _badgeColor = _palette.MutedText;
            _badgeText = Loc.T("BadgeConnecting");

            InitializeUi();
            CreateFormIcon();
            ApplyLocalization();
            ApplyTheme(_isDarkTheme);
            LayoutCards();

            Loc.LanguageChanged += OnLanguageChanged;
        }

        public static void CaptureScreenshot(string outputPath, bool isDark, string langCode)
        {
            if (string.IsNullOrEmpty(outputPath))
            {
                throw new ArgumentException("Output PNG path is required.", "outputPath");
            }

            Loc.SetLanguage(langCode, false);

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

            using (MainForm form = new MainForm(null, true, isDark))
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
            _isDarkTheme = isDark;
            _palette = ThemePalette.For(isDark);

            SuspendLayout();

            this.BackColor = _palette.Bg;
            this.ForeColor = _palette.Text;
            ApplyWindowTitleBarTheme(isDark);

            // Header
            _headerPanel.BackColor = _palette.Bg;
            _lblTitle.ForeColor = _palette.Text;
            _lblSubtitle.ForeColor = _palette.MutedText;

            _cmbLanguage.BackColor = _palette.CardBg;
            _cmbLanguage.ForeColor = _palette.Text;
            _cmbLanguage.Invalidate();

            _btnThemeToggle.Text = Loc.T(isDark ? "ThemeToLight" : "ThemeToDark");
            _btnThemeToggle.BackColor = _palette.Bg;
            _btnThemeToggle.ForeColor = _palette.Text;
            _btnThemeToggle.Invalidate();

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
            _chkEnabled.BackColor = _palette.CardBg;
            _chkEnabled.ForeColor = _palette.Text;

            _lblPresetHeader.ForeColor = _palette.MutedText;
            _lblStopThreshold.ForeColor = _palette.Text;
            _numStopThreshold.BackColor = _palette.InputBg;
            _numStopThreshold.ForeColor = _palette.Text;

            _lblStartThreshold.ForeColor = _palette.Text;
            _numStartThreshold.BackColor = _palette.InputBg;
            _numStartThreshold.ForeColor = _palette.Text;

            _lblOffMode.ForeColor = _palette.Text;
            _cmbOffMode.BackColor = _palette.InputBg;
            _cmbOffMode.ForeColor = _palette.Text;
            _cmbOffMode.Invalidate();
            _lblOffModeHint.ForeColor = _palette.MutedText;

            ApplyButtonStyle(_btnSaveConfig, _palette.PrimaryBtnBg, _palette.PrimaryBtnBorder, _palette.PrimaryBtnFore);
            UpdatePresetButtonHighlights();
            ApplyFeedbackColor();

            // Card 3
            _cardService.BackColor = _palette.CardBg;
            _lblCard3Header.ForeColor = _palette.Accent;
            _lblLastAction.ForeColor = _palette.MutedText;
            _lblUpdatedAt.ForeColor = _palette.MutedText;

            ApplyButtonStyle(_btnInstallService, _palette.DangerBtnBg, _palette.DangerBtnBorder, _palette.DangerBtnFore);
            ApplyButtonStyle(_btnApplyNow, _palette.SecondaryBtnBg, _palette.SecondaryBtnBorder, _palette.SecondaryBtnFore);
            ApplyButtonStyle(_btnHideToTray, _palette.GhostBtnBg, _palette.GhostBtnBorder, _palette.GhostBtnFore);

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
                ApplyButtonStyle(_btnBypass, _palette.SecondaryBtnBg, _palette.SecondaryBtnBorder, _palette.SecondaryBtnFore);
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
                _cmbOffMode.Items.Clear();
                _cmbOffMode.Items.Add(Loc.T("OffModeItemInhibit"));
                _cmbOffMode.Items.Add(Loc.T("OffModeItemHold"));
                _cmbOffMode.Items.Add(Loc.T("OffModeItemAuto"));
                _cmbOffMode.SelectedIndex = prevOffIndex;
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
            this.ClientSize = new Size(DefaultClientWidth, 728);

            _toolTip = new ToolTip();
            _toolTip.AutoPopDelay = 12000;
            _toolTip.InitialDelay = 350;
            _toolTip.ReshowDelay = 150;
            _toolTip.ShowAlways = true;

            // Header
            _headerPanel = new BufferedPanel();
            _headerPanel.Location = new Point(OuterMargin, 12);
            _headerPanel.Size = new Size(CardWidth, 62);
            _headerPanel.BackColor = _palette.Bg;

            _lblTitle = new Label();
            _lblTitle.Text = Loc.T("AppTitle");
            _lblTitle.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);
            _lblTitle.ForeColor = _palette.Text;
            _lblTitle.Location = new Point(0, 2);
            _lblTitle.Size = new Size(360, 28);

            _lblSubtitle = new Label();
            _lblSubtitle.Text = Loc.T("AppSubtitle");
            _lblSubtitle.Font = new Font("Segoe UI", 8.75f, FontStyle.Regular);
            _lblSubtitle.ForeColor = _palette.MutedText;
            _lblSubtitle.Location = new Point(1, 33);
            _lblSubtitle.Size = new Size(416, 20);

            _badgePanel = new BufferedPanel();
            _badgePanel.Location = new Point(366, 0);
            _badgePanel.Size = new Size(238, 28);
            _badgePanel.BackColor = _palette.Bg;
            _badgePanel.Paint += OnStatusBadgePaint;

            _cmbLanguage = new ComboBox();
            _cmbLanguage.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbLanguage.FlatStyle = FlatStyle.Flat;
            _cmbLanguage.DrawMode = DrawMode.OwnerDrawFixed;
            _cmbLanguage.ItemHeight = 19;
            _cmbLanguage.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            _cmbLanguage.Location = new Point(432, 33);
            _cmbLanguage.Size = new Size(58, 26);
            _cmbLanguage.BackColor = _palette.CardBg;
            _cmbLanguage.ForeColor = _palette.Text;
            _cmbLanguage.Cursor = Cursors.Hand;
            string[] displayCodes = Loc.LanguageDisplayCodes;
            for (int i = 0; i < displayCodes.Length; i++)
            {
                _cmbLanguage.Items.Add(displayCodes[i]);
            }
            _cmbLanguage.SelectedIndex = Loc.GetLanguageIndex(Loc.CurrentLanguage);
            _cmbLanguage.DrawItem += OnThemedComboDrawItem;
            _cmbLanguage.SelectedIndexChanged += OnLanguageComboChanged;

            _btnThemeToggle = new Button();
            _btnThemeToggle.UseMnemonic = false;
            _btnThemeToggle.Text = Loc.T(_isDarkTheme ? "ThemeToLight" : "ThemeToDark");
            _btnThemeToggle.Font = new Font("Segoe UI", 8.0f, FontStyle.Bold);
            _btnThemeToggle.Location = new Point(496, 33);
            _btnThemeToggle.Size = new Size(108, 26);
            _btnThemeToggle.FlatStyle = FlatStyle.Flat;
            _btnThemeToggle.UseVisualStyleBackColor = false;
            _btnThemeToggle.FlatAppearance.BorderSize = 0;
            _btnThemeToggle.BackColor = _palette.Bg;
            _btnThemeToggle.ForeColor = _palette.Text;
            _btnThemeToggle.Cursor = Cursors.Hand;
            _btnThemeToggle.Paint += OnThemeTogglePaint;
            _btnThemeToggle.MouseEnter += OnThemeToggleMouseEnter;
            _btnThemeToggle.MouseLeave += OnThemeToggleMouseLeave;
            _btnThemeToggle.Click += OnThemeToggleClick;

            _headerPanel.Controls.Add(_lblTitle);
            _headerPanel.Controls.Add(_lblSubtitle);
            _headerPanel.Controls.Add(_badgePanel);
            _headerPanel.Controls.Add(_cmbLanguage);
            _headerPanel.Controls.Add(_btnThemeToggle);

            // Card 1: Live Battery & Power
            _cardBattery = CreateCardPanel(OuterMargin, 82, CardWidth, 206);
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
            _cardSettings = CreateCardPanel(OuterMargin, 298, CardWidth, 294);
            _lblCard2Header = CreateSectionHeader(Loc.T("Card2Header"), 16, 12, 572);

            _chkEnabled = new CheckBox();
            _chkEnabled.UseMnemonic = false;
            _chkEnabled.Text = Loc.T("ChkEnabled");
            _chkEnabled.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _chkEnabled.ForeColor = _palette.Text;
            _chkEnabled.BackColor = _palette.CardBg;
            _chkEnabled.Location = new Point(16, 36);
            _chkEnabled.Size = new Size(572, 24);
            _chkEnabled.Checked = true;
            _chkEnabled.CheckedChanged += OnSettingInputChanged;

            _lblPresetHeader = new Label();
            _lblPresetHeader.Text = Loc.T("PresetLabel");
            _lblPresetHeader.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
            _lblPresetHeader.ForeColor = _palette.MutedText;
            _lblPresetHeader.Location = new Point(16, 68);
            _lblPresetHeader.Size = new Size(104, 22);

            _btnPreset70 = CreateActionButton(
                Loc.T("Preset70"),
                124, 64, 148, 28,
                _palette.SecondaryBtnBg, _palette.SecondaryBtnBorder, _palette.SecondaryBtnFore);
            _btnPreset70.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            _btnPreset70.Click += OnPreset70Click;

            _btnPreset80 = CreateActionButton(
                Loc.T("Preset80"),
                280, 64, 152, 28,
                _palette.SecondaryBtnBg, _palette.SecondaryBtnBorder, _palette.SecondaryBtnFore);
            _btnPreset80.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            _btnPreset80.Click += OnPreset80Click;

            _btnPreset90 = CreateActionButton(
                Loc.T("Preset90"),
                440, 64, 148, 28,
                _palette.SecondaryBtnBg, _palette.SecondaryBtnBorder, _palette.SecondaryBtnFore);
            _btnPreset90.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            _btnPreset90.Click += OnPreset90Click;

            _lblStopThreshold = new Label();
            _lblStopThreshold.Text = Loc.T("StopThresholdLabel");
            _lblStopThreshold.ForeColor = _palette.Text;
            _lblStopThreshold.Location = new Point(16, 104);
            _lblStopThreshold.Size = new Size(440, 22);

            _numStopThreshold = new NumericUpDown();
            _numStopThreshold.Minimum = 50;
            _numStopThreshold.Maximum = 100;
            _numStopThreshold.Value = 80;
            _numStopThreshold.BackColor = _palette.InputBg;
            _numStopThreshold.ForeColor = _palette.Text;
            _numStopThreshold.BorderStyle = BorderStyle.FixedSingle;
            _numStopThreshold.TextAlign = HorizontalAlignment.Center;
            _numStopThreshold.Location = new Point(498, 101);
            _numStopThreshold.Size = new Size(90, 24);
            _numStopThreshold.ValueChanged += OnSettingInputChanged;

            _lblStartThreshold = new Label();
            _lblStartThreshold.Text = Loc.T("StartThresholdLabel");
            _lblStartThreshold.ForeColor = _palette.Text;
            _lblStartThreshold.Location = new Point(16, 136);
            _lblStartThreshold.Size = new Size(440, 22);

            _numStartThreshold = new NumericUpDown();
            _numStartThreshold.Minimum = 20;
            _numStartThreshold.Maximum = 98;
            _numStartThreshold.Value = 75;
            _numStartThreshold.BackColor = _palette.InputBg;
            _numStartThreshold.ForeColor = _palette.Text;
            _numStartThreshold.BorderStyle = BorderStyle.FixedSingle;
            _numStartThreshold.TextAlign = HorizontalAlignment.Center;
            _numStartThreshold.Location = new Point(498, 133);
            _numStartThreshold.Size = new Size(90, 24);
            _numStartThreshold.ValueChanged += OnSettingInputChanged;

            _lblOffMode = new Label();
            _lblOffMode.Text = Loc.T("OffModeLabel");
            _lblOffMode.ForeColor = _palette.Text;
            _lblOffMode.Location = new Point(16, 168);
            _lblOffMode.Size = new Size(272, 22);

            _cmbOffMode = new ComboBox();
            _cmbOffMode.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbOffMode.FlatStyle = FlatStyle.Flat;
            _cmbOffMode.DrawMode = DrawMode.OwnerDrawFixed;
            _cmbOffMode.ItemHeight = 18;
            _cmbOffMode.BackColor = _palette.InputBg;
            _cmbOffMode.ForeColor = _palette.Text;
            _cmbOffMode.Location = new Point(294, 165);
            _cmbOffMode.Size = new Size(294, 24);
            _cmbOffMode.Items.Add(Loc.T("OffModeItemInhibit"));
            _cmbOffMode.Items.Add(Loc.T("OffModeItemHold"));
            _cmbOffMode.Items.Add(Loc.T("OffModeItemAuto"));
            _cmbOffMode.SelectedIndex = 0;
            _cmbOffMode.DrawItem += OnThemedComboDrawItem;
            _cmbOffMode.SelectedIndexChanged += OnSettingInputChanged;

            _lblOffModeHint = new Label();
            _lblOffModeHint.Text = Loc.T("OffModeHint");
            _lblOffModeHint.Font = new Font("Segoe UI", 8.0f, FontStyle.Regular);
            _lblOffModeHint.ForeColor = _palette.MutedText;
            _lblOffModeHint.Location = new Point(16, 194);
            _lblOffModeHint.Size = new Size(572, 20);

            _btnSaveConfig = CreateActionButton(
                Loc.T("BtnSave"),
                16, 222, 278, 34,
                _palette.PrimaryBtnBg, _palette.PrimaryBtnBorder, _palette.PrimaryBtnFore);
            _btnSaveConfig.Font = new Font("Segoe UI", 9.25f, FontStyle.Bold);
            _btnSaveConfig.Click += OnSaveConfigClick;

            _btnBypass = CreateActionButton(
                Loc.T("BtnTravel"),
                310, 222, 278, 34,
                _palette.SecondaryBtnBg, _palette.SecondaryBtnBorder, _palette.SecondaryBtnFore);
            _btnBypass.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
            _btnBypass.Click += OnBypassClick;

            _lblSettingsFeedback = new Label();
            _lblSettingsFeedback.Text = string.Empty;
            _lblSettingsFeedback.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            _lblSettingsFeedback.ForeColor = _palette.MutedText;
            _lblSettingsFeedback.Location = new Point(16, 264);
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
            _cardService = CreateCardPanel(OuterMargin, 602, CardWidth, 122);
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

            _btnInstallService = CreateActionButton(
                Loc.T("BtnInstallService"),
                16, 82, 356, 30,
                _palette.DangerBtnBg, _palette.DangerBtnBorder, _palette.DangerBtnFore);
            _btnInstallService.Font = new Font("Segoe UI", 9.0f, FontStyle.Bold);
            _btnInstallService.Visible = false;
            _btnInstallService.Click += OnInstallServiceClick;

            _btnApplyNow = CreateActionButton(
                Loc.T("BtnApplyNow"),
                16, 82, 210, 30,
                _palette.SecondaryBtnBg, _palette.SecondaryBtnBorder, _palette.SecondaryBtnFore);
            _btnApplyNow.Font = new Font("Segoe UI", 8.75f, FontStyle.Regular);
            _btnApplyNow.Click += OnApplyNowClick;

            _btnHideToTray = CreateActionButton(
                Loc.T("BtnHideToTray"),
                430, 82, 158, 30,
                _palette.GhostBtnBg, _palette.GhostBtnBorder, _palette.GhostBtnFore);
            _btnHideToTray.Font = new Font("Segoe UI", 8.75f, FontStyle.Regular);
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

        private static Button CreateActionButton(
            string text, int x, int y, int width, int height,
            Color backColor, Color borderColor, Color foreColor)
        {
            Button btn = new Button();
            btn.UseMnemonic = false;
            btn.Text = text;
            btn.Location = new Point(x, y);
            btn.Size = new Size(width, height);
            btn.BackColor = backColor;
            btn.ForeColor = foreColor;
            btn.FlatStyle = FlatStyle.Flat;
            btn.UseVisualStyleBackColor = false;
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = borderColor;
            btn.Cursor = Cursors.Hand;
            return btn;
        }

        private static void ApplyButtonStyle(Button btn, Color backColor, Color borderColor, Color foreColor)
        {
            if (btn == null)
            {
                return;
            }

            btn.BackColor = backColor;
            btn.ForeColor = foreColor;
            btn.FlatAppearance.BorderColor = borderColor;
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
                ApplyButtonStyle(_btnBypass, _palette.SecondaryBtnBg, _palette.SecondaryBtnBorder, _palette.SecondaryBtnFore);
                UpdatePresetButtonHighlights();
                return;
            }

            LimiterConfig cfg = status.Config;

            if (cfg.BypassOnceTo100)
            {
                _btnBypass.Text = Loc.T("BtnTravelCancel");
                ApplyButtonStyle(_btnBypass, _palette.BypassActiveBg, _palette.BypassActiveBorder, _palette.BypassActiveFore);
            }
            else
            {
                _btnBypass.Text = Loc.T("BtnTravel");
                ApplyButtonStyle(_btnBypass, _palette.SecondaryBtnBg, _palette.SecondaryBtnBorder, _palette.SecondaryBtnFore);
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

            int stopVal = (int)_numStopThreshold.Value;
            int startVal = (int)_numStartThreshold.Value;

            ApplyPresetButtonStyle(_btnPreset70, stopVal == 70 && startVal == 65);
            ApplyPresetButtonStyle(_btnPreset80, stopVal == 80 && startVal == 75);
            ApplyPresetButtonStyle(_btnPreset90, stopVal == 90 && startVal == 85);
        }

        private void ApplyPresetButtonStyle(Button btn, bool active)
        {
            if (btn == null)
            {
                return;
            }

            if (active)
            {
                ApplyButtonStyle(btn, _palette.PresetActiveBg, _palette.PresetActiveBorder, _palette.PresetActiveFore);
            }
            else
            {
                ApplyButtonStyle(btn, _palette.SecondaryBtnBg, _palette.SecondaryBtnBorder, _palette.SecondaryBtnFore);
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

        private void OnThemeToggleClick(object sender, EventArgs e)
        {
            bool nextDark = !_isDarkTheme;
            ThemeStorage.SaveIsDark(nextDark);
            ApplyTheme(nextDark);
            if (_context != null)
            {
                _context.ApplyTheme(nextDark);
            }
        }

        private void OnThemeToggleMouseEnter(object sender, EventArgs e)
        {
            _themeButtonHovered = true;
            _btnThemeToggle.Invalidate();
        }

        private void OnThemeToggleMouseLeave(object sender, EventArgs e)
        {
            _themeButtonHovered = false;
            _btnThemeToggle.Invalidate();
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

        private void OnThemedComboDrawItem(object sender, DrawItemEventArgs e)
        {
            ComboBox combo = sender as ComboBox;
            if (combo == null)
            {
                return;
            }

            bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            bool isComboEdit = (e.State & DrawItemState.ComboBoxEdit) == DrawItemState.ComboBoxEdit;

            Color bgColor = isSelected && !isComboEdit
                ? _palette.PresetActiveBg
                : (combo == _cmbLanguage ? _palette.CardBg : _palette.InputBg);
            Color fgColor = isSelected && !isComboEdit ? _palette.Accent : _palette.Text;

            using (SolidBrush bgBrush = new SolidBrush(bgColor))
            {
                e.Graphics.FillRectangle(bgBrush, e.Bounds);
            }

            if (e.Index >= 0 && e.Index < combo.Items.Count)
            {
                string text = combo.Items[e.Index].ToString();
                e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                using (SolidBrush textBrush = new SolidBrush(fgColor))
                using (StringFormat sf = new StringFormat())
                {
                    sf.LineAlignment = StringAlignment.Center;
                    sf.Alignment = combo == _cmbLanguage ? StringAlignment.Center : StringAlignment.Near;
                    RectangleF textRect = combo == _cmbLanguage
                        ? new RectangleF(e.Bounds.X, e.Bounds.Y, e.Bounds.Width, e.Bounds.Height)
                        : new RectangleF(e.Bounds.X + 6f, e.Bounds.Y, Math.Max(1f, e.Bounds.Width - 10f), e.Bounds.Height);
                    e.Graphics.DrawString(text, combo.Font, textBrush, textRect, sf);
                }
            }
        }

        private void OnThemeTogglePaint(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using (SolidBrush outerBg = new SolidBrush(_palette.Bg))
            {
                e.Graphics.FillRectangle(outerBg, _btnThemeToggle.ClientRectangle);
            }

            Rectangle rect = new Rectangle(0, 0, _btnThemeToggle.Width - 1, _btnThemeToggle.Height - 1);
            Color fillColor = _themeButtonHovered ? _palette.ToggleHoverBg : _palette.CardBg;
            Color borderColor = _themeButtonHovered ? _palette.Accent : _palette.CardBorder;

            using (GraphicsPath path = CreateRoundedRect(rect, 12))
            using (SolidBrush fill = new SolidBrush(fillColor))
            using (Pen border = new Pen(borderColor, 1f))
            {
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(border, path);
            }

            using (SolidBrush textBrush = new SolidBrush(_palette.Text))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                RectangleF textRect = new RectangleF(0f, 0f, _btnThemeToggle.Width, _btnThemeToggle.Height);
                e.Graphics.DrawString(_btnThemeToggle.Text, _btnThemeToggle.Font, textBrush, textRect, sf);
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
            Rectangle rect = new Rectangle(0, 0, panel.Width - 1, panel.Height - 1);
            using (GraphicsPath path = CreateRoundedRect(rect, 10))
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
            Rectangle rect = new Rectangle(0, 0, panel.Width - 1, panel.Height - 1);
            using (GraphicsPath path = CreateRoundedRect(rect, 8))
            using (Pen borderPen = new Pen(_palette.BannerBorder, 1f))
            {
                e.Graphics.DrawPath(borderPen, path);
            }

            using (SolidBrush accentBar = new SolidBrush(_palette.Accent))
            {
                e.Graphics.FillRectangle(accentBar, 0, 6, 4, panel.Height - 12);
            }
        }

        private void OnStatusBadgePaint(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Rectangle rect = new Rectangle(0, 0, _badgePanel.Width - 1, _badgePanel.Height - 1);
            int alpha = _isDarkTheme ? 36 : 26;
            Color fillColor = Color.FromArgb(alpha, _badgeColor.R, _badgeColor.G, _badgeColor.B);
            Color borderColor = Color.FromArgb(140, _badgeColor.R, _badgeColor.G, _badgeColor.B);

            using (GraphicsPath path = CreateRoundedRect(rect, 13))
            using (SolidBrush fill = new SolidBrush(fillColor))
            using (Pen border = new Pen(borderColor, 1f))
            {
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(border, path);
            }

            using (SolidBrush dot = new SolidBrush(_badgeColor))
            {
                int dotY = (_badgePanel.Height - 8) / 2;
                e.Graphics.FillEllipse(dot, 12, dotY, 8, 8);
            }

            using (Font f = new Font("Segoe UI", 8.0f, FontStyle.Bold))
            using (SolidBrush textBrush = new SolidBrush(_badgeColor))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Center;
                RectangleF textRect = new RectangleF(25f, 0f, _badgePanel.Width - 30f, _badgePanel.Height);
                e.Graphics.DrawString(_badgeText, f, textBrush, textRect, sf);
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

            Rectangle trackRect = new Rectangle(0, 2, width - 1, height - 5);
            using (GraphicsPath trackPath = CreateRoundedRect(trackRect, 6))
            using (SolidBrush trackBrush = new SolidBrush(_palette.InputBg))
            using (Pen trackBorder = new Pen(_palette.CardBorder, 1f))
            {
                e.Graphics.FillPath(trackBrush, trackPath);
                e.Graphics.DrawPath(trackBorder, trackPath);
            }

            if (_barPercentage > 0)
            {
                int fillWidth = (int)Math.Round(((width - 2) * _barPercentage) / 100.0);
                if (fillWidth < 6)
                {
                    fillWidth = 6;
                }

                Rectangle fillRect = new Rectangle(1, 3, fillWidth, height - 6);
                Color secondary = _barFillColor == _palette.Emerald
                    ? _palette.Accent
                    : Color.FromArgb(
                        Math.Min(255, _barFillColor.R + 30),
                        Math.Min(255, _barFillColor.G + 30),
                        Math.Min(255, _barFillColor.B + 30));

                using (GraphicsPath fillPath = CreateRoundedRect(fillRect, 5))
                using (LinearGradientBrush fillBrush = new LinearGradientBrush(
                    fillRect, _barFillColor, secondary, LinearGradientMode.Horizontal))
                {
                    e.Graphics.FillPath(fillBrush, fillPath);
                }
            }

            if (_barShowThreshold)
            {
                int markerX = (int)Math.Round(((width - 2) * _barThreshold) / 100.0) + 1;
                if (markerX >= width - 2)
                {
                    markerX = width - 3;
                }

                using (Pen markerPen = new Pen(_palette.MarkerColor, 2f))
                {
                    e.Graphics.DrawLine(markerPen, markerX, 0, markerX, height - 1);
                }
            }
        }

        private static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = radius * 2;
            if (diameter > bounds.Width)
            {
                diameter = bounds.Width;
            }
            if (diameter > bounds.Height)
            {
                diameter = bounds.Height;
            }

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
