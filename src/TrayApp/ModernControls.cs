using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace VictusBattery.TrayApp
{
    internal enum ModernButtonStyle
    {
        Secondary = 0,
        Primary = 1,
        Ghost = 2,
        Danger = 3,
        WarningActive = 4,
        ThemeToggle = 5
    }

    internal static class ModernGraphics
    {
        public static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
        {
            return CreateRoundedRect(new RectangleF(bounds.X, bounds.Y, bounds.Width, bounds.Height), (float)radius);
        }

        public static GraphicsPath CreateRoundedRect(RectangleF bounds, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (bounds.Width <= 0f || bounds.Height <= 0f)
            {
                return path;
            }

            float diameter = radius * 2f;
            if (diameter > bounds.Width)
            {
                diameter = bounds.Width;
            }
            if (diameter > bounds.Height)
            {
                diameter = bounds.Height;
            }

            if (diameter <= 0.5f)
            {
                path.AddRectangle(bounds);
                return path;
            }

            RectangleF arc = new RectangleF(bounds.Location, new SizeF(diameter, diameter));
            path.AddArc(arc, 180f, 90f);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270f, 90f);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0f, 90f);
            arc.X = bounds.Left;
            path.AddArc(arc, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        public static Color GetHostBackground(Control ctrl, ThemeColors theme)
        {
            if (ctrl != null && ctrl.Parent != null)
            {
                return ctrl.Parent.BackColor;
            }

            return theme != null ? theme.CardBg : Color.FromArgb(20, 24, 33);
        }

        public static int ClampInt(int value, int min, int max)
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
    }

    internal sealed class ModernButton : Control
    {
        private ThemeColors _theme;
        private ModernButtonStyle _style;
        private bool _isActive;
        private bool _useGradient;
        private int _cornerRadius;
        private bool _isHovered;
        private bool _isPressed;

        public ModernButton()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable |
                ControlStyles.StandardClick,
                true);

            _theme = ThemePalettes.Get(ThemePalettes.DefaultPaletteKey, true);
            _style = ModernButtonStyle.Secondary;
            _useGradient = true;
            _cornerRadius = 8;
            this.Cursor = Cursors.Hand;
            this.Font = new Font("Segoe UI", 9.0f, FontStyle.Bold);
            this.Size = new Size(140, 34);
        }

        public ThemeColors Theme
        {
            get { return _theme; }
            set
            {
                _theme = value != null ? value : ThemePalettes.Get(ThemePalettes.DefaultPaletteKey, true);
                Invalidate();
            }
        }

        public ModernButtonStyle ButtonStyle
        {
            get { return _style; }
            set
            {
                if (_style != value)
                {
                    _style = value;
                    Invalidate();
                }
            }
        }

        public bool IsActive
        {
            get { return _isActive; }
            set
            {
                if (_isActive != value)
                {
                    _isActive = value;
                    Invalidate();
                }
            }
        }

        public bool UseGradient
        {
            get { return _useGradient; }
            set
            {
                if (_useGradient != value)
                {
                    _useGradient = value;
                    Invalidate();
                }
            }
        }

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set
            {
                int next = value < 0 ? 0 : value;
                if (_cornerRadius != next)
                {
                    _cornerRadius = next;
                    Invalidate();
                }
            }
        }

        public override string Text
        {
            get { return base.Text; }
            set
            {
                base.Text = value;
                Invalidate();
            }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            this.Cursor = this.Enabled ? Cursors.Hand : Cursors.Default;
            if (!this.Enabled)
            {
                _isHovered = false;
                _isPressed = false;
            }
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            if (this.Enabled)
            {
                _isHovered = true;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHovered = false;
            _isPressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (this.Enabled && e.Button == MouseButtons.Left)
            {
                Focus();
                _isPressed = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_isPressed)
            {
                _isPressed = false;
                Invalidate();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (this.Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Return))
            {
                _isPressed = true;
                Invalidate();
                e.Handled = true;
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if (_isPressed && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Return))
            {
                _isPressed = false;
                Invalidate();
                if (this.Enabled)
                {
                    OnClick(EventArgs.Empty);
                }
                e.Handled = true;
            }
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            _isPressed = false;
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            Color hostBg = ModernGraphics.GetHostBackground(this, _theme);
            using (SolidBrush b = new SolidBrush(hostBg))
            {
                pevent.Graphics.FillRectangle(b, this.ClientRectangle);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ThemeColors t = _theme != null ? _theme : ThemePalettes.Get(ThemePalettes.DefaultPaletteKey, true);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color hostBg = ModernGraphics.GetHostBackground(this, t);
            using (SolidBrush bgClear = new SolidBrush(hostBg))
            {
                g.FillRectangle(bgClear, this.ClientRectangle);
            }

            if (this.Width <= 2 || this.Height <= 2)
            {
                return;
            }

            RectangleF rect = new RectangleF(0.5f, 0.5f, this.Width - 1.5f, this.Height - 1.5f);
            Color fillStart;
            Color fillEnd;
            Color borderColor;
            Color textColor;
            float borderWidth = 1.0f;

            ResolveColors(t, out fillStart, out fillEnd, out borderColor, out textColor, out borderWidth);

            using (GraphicsPath path = ModernGraphics.CreateRoundedRect(rect, (float)_cornerRadius))
            {
                if (fillStart == fillEnd)
                {
                    using (SolidBrush fillBrush = new SolidBrush(fillStart))
                    {
                        g.FillPath(fillBrush, path);
                    }
                }
                else
                {
                    using (LinearGradientBrush grad = new LinearGradientBrush(
                        rect, fillStart, fillEnd, LinearGradientMode.Horizontal))
                    {
                        g.FillPath(grad, path);
                    }
                }

                if (borderWidth > 0f)
                {
                    using (Pen borderPen = new Pen(borderColor, borderWidth))
                    {
                        g.DrawPath(borderPen, path);
                    }
                }
            }

            if (this.Focused && this.ShowFocusCues && this.Enabled)
            {
                RectangleF focusRect = new RectangleF(2.5f, 2.5f, this.Width - 5.5f, this.Height - 5.5f);
                using (GraphicsPath focusPath = ModernGraphics.CreateRoundedRect(focusRect, Math.Max(2f, _cornerRadius - 2f)))
                using (Pen focusPen = new Pen(Color.FromArgb(140, t.Accent), 1.0f))
                {
                    g.DrawPath(focusPen, focusPath);
                }
            }

            string caption = this.Text != null ? this.Text : string.Empty;
            float yOffset = _isPressed && this.Enabled ? 0.8f : 0f;
            RectangleF textRect = new RectangleF(8f, yOffset, Math.Max(1f, this.Width - 16f), this.Height);

            using (SolidBrush textBrush = new SolidBrush(textColor))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                sf.HotkeyPrefix = HotkeyPrefix.None;
                g.DrawString(caption, this.Font, textBrush, textRect, sf);
            }
        }

        private void ResolveColors(
            ThemeColors t,
            out Color fillStart,
            out Color fillEnd,
            out Color borderColor,
            out Color textColor,
            out float borderWidth)
        {
            borderWidth = 1.0f;

            if (!this.Enabled)
            {
                fillStart = t.IsDark ? ThemePalettes.Blend(t.CardBg, t.InputBg, 0.5) : ThemePalettes.Blend(t.CardBg, t.Bg, 0.7);
                fillEnd = fillStart;
                borderColor = t.CardBorder;
                textColor = ThemePalettes.Blend(t.MutedText, t.CardBg, 0.35);
                return;
            }

            if (_style == ModernButtonStyle.Primary)
            {
                Color baseStart = t.Accent;
                Color baseEnd = _useGradient ? t.AccentSecondary : t.Accent;
                if (_isPressed)
                {
                    fillStart = ThemePalettes.Blend(baseStart, Color.Black, 0.16);
                    fillEnd = ThemePalettes.Blend(baseEnd, Color.Black, 0.16);
                }
                else if (_isHovered)
                {
                    fillStart = t.AccentHover;
                    fillEnd = _useGradient ? ThemePalettes.Blend(t.AccentSecondary, Color.White, 0.12) : t.AccentHover;
                }
                else
                {
                    fillStart = baseStart;
                    fillEnd = baseEnd;
                }

                borderColor = _isHovered ? t.AccentHover : t.Accent;
                textColor = t.AccentText;
                borderWidth = 1.0f;
                return;
            }

            if (_style == ModernButtonStyle.Danger)
            {
                fillStart = _isPressed
                    ? ThemePalettes.Blend(t.DangerBtnBg, Color.Black, 0.18)
                    : (_isHovered ? t.DangerBtnHover : t.DangerBtnBg);
                fillEnd = fillStart;
                borderColor = t.DangerBtnBorder;
                textColor = t.DangerBtnFore;
                return;
            }

            if (_style == ModernButtonStyle.WarningActive)
            {
                fillStart = _isPressed
                    ? ThemePalettes.Blend(t.BypassActiveBg, Color.Black, 0.14)
                    : (_isHovered ? t.BypassActiveHover : t.BypassActiveBg);
                fillEnd = fillStart;
                borderColor = t.BypassActiveBorder;
                textColor = t.BypassActiveFore;
                borderWidth = 1.3f;
                return;
            }

            if (_style == ModernButtonStyle.ThemeToggle)
            {
                fillStart = _isPressed
                    ? ThemePalettes.Blend(t.SecondaryBtnBg, t.Accent, 0.15)
                    : (_isHovered ? t.SecondaryBtnHover : t.CardBg);
                fillEnd = fillStart;
                borderColor = _isHovered ? t.Accent : t.CardBorder;
                textColor = t.Text;
                return;
            }

            if (_style == ModernButtonStyle.Ghost)
            {
                fillStart = _isPressed
                    ? ThemePalettes.Blend(t.GhostBtnHover, Color.Black, 0.10)
                    : (_isHovered ? t.GhostBtnHover : t.GhostBtnBg);
                fillEnd = fillStart;
                borderColor = _isHovered ? t.SecondaryBtnBorder : t.GhostBtnBorder;
                textColor = _isHovered ? t.Text : t.GhostBtnFore;
                return;
            }

            // Secondary (supports IsActive highlight for Quick Presets)
            if (_isActive)
            {
                fillStart = _isPressed
                    ? ThemePalettes.Blend(t.PresetActiveBg, Color.Black, 0.12)
                    : (_isHovered ? t.PresetActiveHover : t.PresetActiveBg);
                fillEnd = fillStart;
                borderColor = t.PresetActiveBorder;
                textColor = t.PresetActiveFore;
                borderWidth = 1.4f;
                return;
            }

            fillStart = _isPressed
                ? ThemePalettes.Blend(t.SecondaryBtnBg, Color.Black, 0.10)
                : (_isHovered ? t.SecondaryBtnHover : t.SecondaryBtnBg);
            fillEnd = fillStart;
            borderColor = _isHovered ? t.Accent : t.SecondaryBtnBorder;
            textColor = t.Text;
        }
    }

    internal sealed class ModernToggleSwitch : Control
    {
        private const int TrackWidth = 44;
        private const int TrackHeight = 22;
        private const int ThumbDiameter = 16;

        private ThemeColors _theme;
        private bool _checked;
        private bool _isHovered;
        private bool _isPressed;

        public event EventHandler CheckedChanged;

        public ModernToggleSwitch()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable,
                true);

            _theme = ThemePalettes.Get(ThemePalettes.DefaultPaletteKey, true);
            this.Cursor = Cursors.Hand;
            this.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            this.Size = new Size(320, 26);
        }

        public ThemeColors Theme
        {
            get { return _theme; }
            set
            {
                _theme = value != null ? value : ThemePalettes.Get(ThemePalettes.DefaultPaletteKey, true);
                Invalidate();
            }
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    Invalidate();
                    OnCheckedChanged(EventArgs.Empty);
                }
            }
        }

        public override string Text
        {
            get { return base.Text; }
            set
            {
                base.Text = value;
                Invalidate();
            }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            this.Cursor = this.Enabled ? Cursors.Hand : Cursors.Default;
            if (!this.Enabled)
            {
                _isHovered = false;
                _isPressed = false;
            }
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            if (this.Enabled)
            {
                _isHovered = true;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHovered = false;
            _isPressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (this.Enabled && e.Button == MouseButtons.Left)
            {
                Focus();
                _isPressed = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_isPressed)
            {
                _isPressed = false;
                if (this.Enabled && e.Button == MouseButtons.Left && this.ClientRectangle.Contains(e.Location))
                {
                    this.Checked = !this.Checked;
                }
                else
                {
                    Invalidate();
                }
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (this.Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Return))
            {
                this.Checked = !this.Checked;
                e.Handled = true;
            }
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            _isPressed = false;
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            Color hostBg = ModernGraphics.GetHostBackground(this, _theme);
            using (SolidBrush b = new SolidBrush(hostBg))
            {
                pevent.Graphics.FillRectangle(b, this.ClientRectangle);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ThemeColors t = _theme != null ? _theme : ThemePalettes.Get(ThemePalettes.DefaultPaletteKey, true);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color hostBg = ModernGraphics.GetHostBackground(this, t);
            using (SolidBrush bgClear = new SolidBrush(hostBg))
            {
                g.FillRectangle(bgClear, this.ClientRectangle);
            }

            float trackY = (this.Height - TrackHeight) / 2.0f;
            if (trackY < 0f)
            {
                trackY = 0f;
            }

            RectangleF trackRect = new RectangleF(1.0f, trackY, TrackWidth - 1.0f, TrackHeight - 1.0f);
            float radius = (TrackHeight - 1.0f) / 2.0f;

            Color trackFill;
            Color trackBorder;
            Color thumbColor;
            Color labelColor;

            if (!this.Enabled)
            {
                trackFill = _checked
                    ? ThemePalettes.Blend(t.Accent, t.CardBg, 0.60)
                    : t.ToggleTrackOff;
                trackBorder = t.CardBorder;
                thumbColor = ThemePalettes.Blend(t.MutedText, t.CardBg, 0.30);
                labelColor = t.MutedText;
            }
            else if (_checked)
            {
                trackFill = _isHovered ? t.AccentHover : t.Accent;
                trackBorder = _isHovered ? t.AccentSecondary : t.Accent;
                thumbColor = t.AccentText;
                labelColor = t.Text;
            }
            else
            {
                trackFill = _isHovered ? t.InputHoverBg : t.ToggleTrackOff;
                trackBorder = _isHovered ? t.Accent : t.InputBorder;
                thumbColor = _isHovered ? t.Text : t.ToggleThumb;
                labelColor = t.Text;
            }

            using (GraphicsPath trackPath = ModernGraphics.CreateRoundedRect(trackRect, radius))
            using (SolidBrush fillBrush = new SolidBrush(trackFill))
            using (Pen borderPen = new Pen(trackBorder, 1.3f))
            {
                g.FillPath(fillBrush, trackPath);
                g.DrawPath(borderPen, trackPath);
            }

            float thumbSize = _isPressed && this.Enabled ? ThumbDiameter + 1.5f : ThumbDiameter;
            float thumbY = trackRect.Y + (trackRect.Height - thumbSize) / 2.0f;
            float thumbX = _checked
                ? (trackRect.Right - thumbSize - 3.0f)
                : (trackRect.Left + 3.0f);

            using (SolidBrush thumbBrush = new SolidBrush(thumbColor))
            {
                g.FillEllipse(thumbBrush, thumbX, thumbY, thumbSize, thumbSize);
            }

            if (this.Focused && this.ShowFocusCues && this.Enabled)
            {
                RectangleF focusRect = new RectangleF(0f, Math.Max(0f, trackY - 1f), TrackWidth + 1f, TrackHeight + 1f);
                using (GraphicsPath focusPath = ModernGraphics.CreateRoundedRect(focusRect, radius + 1f))
                using (Pen focusPen = new Pen(Color.FromArgb(140, t.Accent), 1.0f))
                {
                    g.DrawPath(focusPen, focusPath);
                }
            }

            string caption = this.Text != null ? this.Text : string.Empty;
            if (caption.Length > 0 && this.Width > TrackWidth + 12)
            {
                float textX = TrackWidth + 11.0f;
                RectangleF textRect = new RectangleF(textX, 0f, this.Width - textX, this.Height);
                using (SolidBrush textBrush = new SolidBrush(labelColor))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Near;
                    sf.LineAlignment = StringAlignment.Center;
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    sf.FormatFlags = StringFormatFlags.NoWrap;
                    sf.HotkeyPrefix = HotkeyPrefix.None;
                    g.DrawString(caption, this.Font, textBrush, textRect, sf);
                }
            }
        }

        private void OnCheckedChanged(EventArgs e)
        {
            EventHandler handler = CheckedChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }
    }

    internal sealed class ModernStepper : Control
    {
        private const int ButtonZoneWidth = 34;

        private ThemeColors _theme;
        private int _minimum;
        private int _maximum;
        private int _value;
        private int _step;
        private string _suffix;

        private int _hoverZone; // 0 = none, -1 = minus, 1 = plus, 2 = center
        private int _pressedZone; // 0 = none, -1 = minus, 1 = plus
        private Timer _repeatTimer;
        private int _repeatStage;

        public event EventHandler ValueChanged;

        public ModernStepper()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable,
                true);

            _theme = ThemePalettes.Get(ThemePalettes.DefaultPaletteKey, true);
            _minimum = 0;
            _maximum = 100;
            _value = 80;
            _step = 1;
            _suffix = "%";

            _repeatTimer = new Timer();
            _repeatTimer.Interval = 360;
            _repeatTimer.Tick += OnRepeatTimerTick;

            this.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            this.Size = new Size(124, 32);
            this.Cursor = Cursors.Default;
        }

        public ThemeColors Theme
        {
            get { return _theme; }
            set
            {
                _theme = value != null ? value : ThemePalettes.Get(ThemePalettes.DefaultPaletteKey, true);
                Invalidate();
            }
        }

        public int Minimum
        {
            get { return _minimum; }
            set
            {
                _minimum = value;
                if (_maximum < _minimum)
                {
                    _maximum = _minimum;
                }
                if (_value < _minimum)
                {
                    this.Value = _minimum;
                }
                else
                {
                    Invalidate();
                }
            }
        }

        public int Maximum
        {
            get { return _maximum; }
            set
            {
                _maximum = value;
                if (_minimum > _maximum)
                {
                    _minimum = _maximum;
                }
                if (_value > _maximum)
                {
                    this.Value = _maximum;
                }
                else
                {
                    Invalidate();
                }
            }
        }

        public int Step
        {
            get { return _step; }
            set { _step = value < 1 ? 1 : value; }
        }

        public string Suffix
        {
            get { return _suffix; }
            set
            {
                _suffix = value != null ? value : string.Empty;
                Invalidate();
            }
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int clamped = ModernGraphics.ClampInt(value, _minimum, _maximum);
                if (_value != clamped)
                {
                    _value = clamped;
                    Invalidate();
                    OnValueChanged(EventArgs.Empty);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _repeatTimer != null)
            {
                _repeatTimer.Stop();
                _repeatTimer.Tick -= OnRepeatTimerTick;
                _repeatTimer.Dispose();
                _repeatTimer = null;
            }
            base.Dispose(disposing);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Left || keyData == Keys.Right ||
                keyData == Keys.Up || keyData == Keys.Down)
            {
                return true;
            }
            return base.IsInputKey(keyData);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!this.Enabled)
            {
                StopRepeat();
                _hoverZone = 0;
                _pressedZone = 0;
                this.Cursor = Cursors.Default;
            }
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!this.Enabled)
            {
                return;
            }

            int zone = HitTestZone(e.Location);
            if (zone != _hoverZone)
            {
                _hoverZone = zone;
                Invalidate();
            }

            bool clickable = (zone == -1 && _value > _minimum) || (zone == 1 && _value < _maximum);
            this.Cursor = clickable ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            StopRepeat();
            _hoverZone = 0;
            _pressedZone = 0;
            this.Cursor = Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!this.Enabled || e.Button != MouseButtons.Left)
            {
                return;
            }

            Focus();
            int zone = HitTestZone(e.Location);
            if (zone == -1 || zone == 1)
            {
                _pressedZone = zone;
                ApplyStep(zone * _step);
                _repeatStage = 0;
                _repeatTimer.Interval = 360;
                _repeatTimer.Start();
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            StopRepeat();
            if (_pressedZone != 0)
            {
                _pressedZone = 0;
                Invalidate();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!this.Enabled || e.Delta == 0)
            {
                return;
            }

            ApplyStep(e.Delta > 0 ? _step : -_step);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!this.Enabled)
            {
                return;
            }

            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down)
            {
                ApplyStep(-_step);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up)
            {
                ApplyStep(_step);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.PageDown)
            {
                ApplyStep(-_step * 5);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.PageUp)
            {
                ApplyStep(_step * 5);
                e.Handled = true;
            }
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            StopRepeat();
            _pressedZone = 0;
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            Color hostBg = ModernGraphics.GetHostBackground(this, _theme);
            using (SolidBrush b = new SolidBrush(hostBg))
            {
                pevent.Graphics.FillRectangle(b, this.ClientRectangle);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ThemeColors t = _theme != null ? _theme : ThemePalettes.Get(ThemePalettes.DefaultPaletteKey, true);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color hostBg = ModernGraphics.GetHostBackground(this, t);
            using (SolidBrush bgClear = new SolidBrush(hostBg))
            {
                g.FillRectangle(bgClear, this.ClientRectangle);
            }

            if (this.Width <= 10 || this.Height <= 6)
            {
                return;
            }

            int btnW = Math.Min(ButtonZoneWidth, this.Width / 3);
            RectangleF rect = new RectangleF(0.5f, 0.5f, this.Width - 1.5f, this.Height - 1.5f);

            Color containerFill = this.Enabled ? t.InputBg : ThemePalettes.Blend(t.InputBg, t.CardBg, 0.5);
            Color borderColor = !this.Enabled
                ? t.CardBorder
                : ((_hoverZone != 0 || (this.Focused && this.ShowFocusCues)) ? t.Accent : t.InputBorder);

            using (GraphicsPath outerPath = ModernGraphics.CreateRoundedRect(rect, 8f))
            {
                using (SolidBrush fillBrush = new SolidBrush(containerFill))
                {
                    g.FillPath(fillBrush, outerPath);
                }

                Region prevClip = g.Clip;
                g.SetClip(outerPath, CombineMode.Intersect);

                // Left minus zone highlight
                if (this.Enabled && _value > _minimum && (_pressedZone == -1 || _hoverZone == -1))
                {
                    Color zColor = _pressedZone == -1
                        ? ThemePalettes.Blend(t.InputHoverBg, t.Accent, 0.25)
                        : t.InputHoverBg;
                    using (SolidBrush zb = new SolidBrush(zColor))
                    {
                        g.FillRectangle(zb, 0f, 0f, btnW, this.Height);
                    }
                }

                // Right plus zone highlight
                if (this.Enabled && _value < _maximum && (_pressedZone == 1 || _hoverZone == 1))
                {
                    Color zColor = _pressedZone == 1
                        ? ThemePalettes.Blend(t.InputHoverBg, t.Accent, 0.25)
                        : t.InputHoverBg;
                    using (SolidBrush zb = new SolidBrush(zColor))
                    {
                        g.FillRectangle(zb, this.Width - btnW, 0f, btnW, this.Height);
                    }
                }

                g.Clip = prevClip;

                // Subtle vertical dividers
                using (Pen divPen = new Pen(t.CardBorder, 1.0f))
                {
                    g.DrawLine(divPen, btnW, 6f, btnW, this.Height - 6f);
                    g.DrawLine(divPen, this.Width - btnW, 6f, this.Width - btnW, this.Height - 6f);
                }

                using (Pen borderPen = new Pen(borderColor, (this.Focused && this.Enabled) ? 1.3f : 1.0f))
                {
                    g.DrawPath(borderPen, outerPath);
                }
            }

            // Minus glyph
            bool canDec = this.Enabled && _value > _minimum;
            Color minusColor = !canDec
                ? ThemePalettes.Blend(t.MutedText, t.InputBg, 0.45)
                : (_hoverZone == -1 || _pressedZone == -1 ? t.Accent : t.Text);

            float cy = this.Height / 2.0f;
            float minusCx = btnW / 2.0f;
            using (Pen symPen = new Pen(minusColor, 1.8f))
            {
                symPen.StartCap = LineCap.Round;
                symPen.EndCap = LineCap.Round;
                g.DrawLine(symPen, minusCx - 4.5f, cy, minusCx + 4.5f, cy);
            }

            // Plus glyph
            bool canInc = this.Enabled && _value < _maximum;
            Color plusColor = !canInc
                ? ThemePalettes.Blend(t.MutedText, t.InputBg, 0.45)
                : (_hoverZone == 1 || _pressedZone == 1 ? t.Accent : t.Text);

            float plusCx = this.Width - (btnW / 2.0f);
            using (Pen symPen = new Pen(plusColor, 1.8f))
            {
                symPen.StartCap = LineCap.Round;
                symPen.EndCap = LineCap.Round;
                g.DrawLine(symPen, plusCx - 4.5f, cy, plusCx + 4.5f, cy);
                g.DrawLine(symPen, plusCx, cy - 4.5f, plusCx, cy + 4.5f);
            }

            // Center value text
            Color valColor = this.Enabled ? t.Text : t.MutedText;
            string valueText = string.Format("{0}{1}", _value, _suffix);
            RectangleF valRect = new RectangleF(btnW, 0f, Math.Max(1f, this.Width - (btnW * 2)), this.Height);

            using (SolidBrush valBrush = new SolidBrush(valColor))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                sf.HotkeyPrefix = HotkeyPrefix.None;
                g.DrawString(valueText, this.Font, valBrush, valRect, sf);
            }
        }

        private int HitTestZone(Point pt)
        {
            int btnW = Math.Min(ButtonZoneWidth, this.Width / 3);
            if (pt.X < btnW)
            {
                return -1;
            }
            if (pt.X >= this.Width - btnW)
            {
                return 1;
            }
            return 2;
        }

        private void ApplyStep(int delta)
        {
            this.Value = _value + delta;
        }

        private void OnRepeatTimerTick(object sender, EventArgs e)
        {
            if (!this.Enabled || _pressedZone == 0)
            {
                StopRepeat();
                return;
            }

            if (_repeatStage == 0)
            {
                _repeatStage = 1;
                _repeatTimer.Interval = 65;
            }

            ApplyStep(_pressedZone * _step);
        }

        private void StopRepeat()
        {
            if (_repeatTimer != null && _repeatTimer.Enabled)
            {
                _repeatTimer.Stop();
            }
        }

        private void OnValueChanged(EventArgs e)
        {
            EventHandler handler = ValueChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }
    }

    internal sealed class ModernDropdown : Control
    {
        private readonly List<string> _items;
        private readonly List<Color> _swatchColors;
        private readonly ContextMenuStrip _menu;

        private ThemeColors _theme;
        private int _selectedIndex;
        private int _cornerRadius;
        private bool _isHovered;
        private bool _isMenuOpen;
        private int _lastMenuClosedTick;

        public event EventHandler SelectedIndexChanged;

        public ModernDropdown()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable,
                true);

            _items = new List<string>();
            _swatchColors = new List<Color>();
            _theme = ThemePalettes.Get(ThemePalettes.DefaultPaletteKey, true);
            _selectedIndex = -1;
            _cornerRadius = 7;

            _menu = new ContextMenuStrip();
            _menu.ShowImageMargin = true;
            _menu.ShowCheckMargin = false;
            _menu.Closed += OnMenuClosed;

            this.Cursor = Cursors.Hand;
            this.Font = new Font("Segoe UI", 8.75f, FontStyle.Regular);
            this.Size = new Size(140, 28);
        }

        public ThemeColors Theme
        {
            get { return _theme; }
            set
            {
                _theme = value != null ? value : ThemePalettes.Get(ThemePalettes.DefaultPaletteKey, true);
                ApplyMenuTheme();
                Invalidate();
            }
        }

        public List<string> Items
        {
            get { return _items; }
        }

        public List<Color> ItemSwatchColors
        {
            get { return _swatchColors; }
        }

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set
            {
                int next = value < 0 ? 0 : value;
                if (_cornerRadius != next)
                {
                    _cornerRadius = next;
                    Invalidate();
                }
            }
        }

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                int next = value;
                if (next < -1)
                {
                    next = -1;
                }
                if (next >= _items.Count)
                {
                    next = _items.Count - 1;
                }

                if (_selectedIndex != next)
                {
                    _selectedIndex = next;
                    Invalidate();
                    OnSelectedIndexChanged(EventArgs.Empty);
                }
                else
                {
                    Invalidate();
                }
            }
        }

        public string SelectedItem
        {
            get
            {
                if (_selectedIndex >= 0 && _selectedIndex < _items.Count)
                {
                    return _items[_selectedIndex];
                }
                return string.Empty;
            }
        }

        public void SetItems(IEnumerable<string> items, int selectedIndex)
        {
            _items.Clear();
            if (items != null)
            {
                foreach (string item in items)
                {
                    _items.Add(item != null ? item : string.Empty);
                }
            }

            if (_items.Count == 0)
            {
                _selectedIndex = -1;
            }
            else
            {
                _selectedIndex = ModernGraphics.ClampInt(selectedIndex, 0, _items.Count - 1);
            }

            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _menu != null)
            {
                _menu.Closed -= OnMenuClosed;
                _menu.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Down || keyData == Keys.Up)
            {
                return true;
            }
            return base.IsInputKey(keyData);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            this.Cursor = this.Enabled ? Cursors.Hand : Cursors.Default;
            if (!this.Enabled)
            {
                _isHovered = false;
                if (_menu != null && _menu.Visible)
                {
                    _menu.Close();
                }
            }
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            if (this.Enabled)
            {
                _isHovered = true;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHovered = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!this.Enabled || e.Button != MouseButtons.Left)
            {
                return;
            }

            Focus();
            int elapsed = unchecked(Environment.TickCount - _lastMenuClosedTick);
            if (_isMenuOpen || (elapsed >= 0 && elapsed < 180))
            {
                return;
            }

            ShowDropdownMenu();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!this.Enabled)
            {
                return;
            }

            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Return)
            {
                ShowDropdownMenu();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Down && _items.Count > 0)
            {
                if (_selectedIndex < _items.Count - 1)
                {
                    this.SelectedIndex = _selectedIndex + 1;
                }
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Up && _items.Count > 0)
            {
                if (_selectedIndex > 0)
                {
                    this.SelectedIndex = _selectedIndex - 1;
                }
                e.Handled = true;
            }
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            Color hostBg = ModernGraphics.GetHostBackground(this, _theme);
            using (SolidBrush b = new SolidBrush(hostBg))
            {
                pevent.Graphics.FillRectangle(b, this.ClientRectangle);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ThemeColors t = _theme != null ? _theme : ThemePalettes.Get(ThemePalettes.DefaultPaletteKey, true);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color hostBg = ModernGraphics.GetHostBackground(this, t);
            using (SolidBrush bgClear = new SolidBrush(hostBg))
            {
                g.FillRectangle(bgClear, this.ClientRectangle);
            }

            if (this.Width <= 4 || this.Height <= 4)
            {
                return;
            }

            RectangleF rect = new RectangleF(0.5f, 0.5f, this.Width - 1.5f, this.Height - 1.5f);
            bool activeHighlight = this.Enabled && (_isHovered || _isMenuOpen || (this.Focused && this.ShowFocusCues));

            Color fillColor = !this.Enabled
                ? ThemePalettes.Blend(t.InputBg, t.CardBg, 0.5)
                : ((_isHovered || _isMenuOpen) ? t.InputHoverBg : t.InputBg);

            Color borderColor = !this.Enabled
                ? t.CardBorder
                : (activeHighlight ? t.Accent : t.InputBorder);

            using (GraphicsPath path = ModernGraphics.CreateRoundedRect(rect, (float)_cornerRadius))
            using (SolidBrush fillBrush = new SolidBrush(fillColor))
            using (Pen borderPen = new Pen(borderColor, (_isMenuOpen || this.Focused) && this.Enabled ? 1.3f : 1.0f))
            {
                g.FillPath(fillBrush, path);
                g.DrawPath(borderPen, path);
            }

            float leftPad = 10f;
            if (_selectedIndex >= 0 && _selectedIndex < _swatchColors.Count)
            {
                Color swatch = _swatchColors[_selectedIndex];
                float dotSize = 8f;
                float dotY = (this.Height - dotSize) / 2.0f;
                using (SolidBrush dotBrush = new SolidBrush(swatch))
                {
                    g.FillEllipse(dotBrush, leftPad, dotY, dotSize, dotSize);
                }
                leftPad += 14f;
            }

            float chevronZone = 22f;
            string text = this.SelectedItem;
            Color textColor = this.Enabled ? t.Text : t.MutedText;
            RectangleF textRect = new RectangleF(leftPad, 0f, Math.Max(1f, this.Width - leftPad - chevronZone), this.Height);

            using (SolidBrush textBrush = new SolidBrush(textColor))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                sf.HotkeyPrefix = HotkeyPrefix.None;
                g.DrawString(text, this.Font, textBrush, textRect, sf);
            }

            // Custom anti-aliased thin vector chevron
            Color chevColor = !this.Enabled
                ? ThemePalettes.Blend(t.MutedText, t.InputBg, 0.4)
                : ((_isHovered || _isMenuOpen) ? t.Text : t.MutedText);

            float cx = this.Width - 13.0f;
            float cy = this.Height / 2.0f;
            using (Pen chevPen = new Pen(chevColor, 1.7f))
            {
                chevPen.StartCap = LineCap.Round;
                chevPen.EndCap = LineCap.Round;
                chevPen.LineJoin = LineJoin.Round;

                if (_isMenuOpen)
                {
                    PointF[] upPts = new PointF[]
                    {
                        new PointF(cx - 4.0f, cy + 2.0f),
                        new PointF(cx, cy - 2.0f),
                        new PointF(cx + 4.0f, cy + 2.0f)
                    };
                    g.DrawLines(chevPen, upPts);
                }
                else
                {
                    PointF[] downPts = new PointF[]
                    {
                        new PointF(cx - 4.0f, cy - 2.0f),
                        new PointF(cx, cy + 2.0f),
                        new PointF(cx + 4.0f, cy - 2.0f)
                    };
                    g.DrawLines(chevPen, downPts);
                }
            }
        }

        private void ApplyMenuTheme()
        {
            if (_menu == null || _menu.IsDisposed)
            {
                return;
            }

            ThemeColors t = _theme != null ? _theme : ThemePalettes.Get(ThemePalettes.DefaultPaletteKey, true);
            _menu.Renderer = new ModernMenuRenderer(t);
            _menu.BackColor = t.MenuBg;
            _menu.ForeColor = t.Text;
            _menu.Font = this.Font;
        }

        private void ShowDropdownMenu()
        {
            if (_items.Count == 0)
            {
                return;
            }

            ApplyMenuTheme();

            // Dispose previous items cleanly
            for (int i = _menu.Items.Count - 1; i >= 0; i--)
            {
                ToolStripItem oldItem = _menu.Items[i];
                _menu.Items.RemoveAt(i);
                oldItem.Dispose();
            }

            _menu.MinimumSize = new Size(this.Width, 0);

            for (int i = 0; i < _items.Count; i++)
            {
                int indexCopy = i;
                ToolStripMenuItem item = new ToolStripMenuItem(_items[i]);
                item.Checked = (i == _selectedIndex);
                item.Font = (i == _selectedIndex)
                    ? new Font(this.Font, FontStyle.Bold)
                    : this.Font;

                if (i < _swatchColors.Count)
                {
                    item.Tag = _swatchColors[i];
                }

                item.Click += delegate
                {
                    this.SelectedIndex = indexCopy;
                };

                _menu.Items.Add(item);
            }

            _isMenuOpen = true;
            Invalidate();
            _menu.Show(this, new Point(0, this.Height + 2));
        }

        private void OnMenuClosed(object sender, ToolStripDropDownClosedEventArgs e)
        {
            _isMenuOpen = false;
            _lastMenuClosedTick = Environment.TickCount;
            Invalidate();
        }

        private void OnSelectedIndexChanged(EventArgs e)
        {
            EventHandler handler = SelectedIndexChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }
    }

    internal sealed class ModernMenuColorTable : ProfessionalColorTable
    {
        private readonly ThemeColors _theme;

        public ModernMenuColorTable(ThemeColors theme)
        {
            _theme = theme != null ? theme : ThemePalettes.Get(ThemePalettes.DefaultPaletteKey, true);
        }

        public override Color MenuItemSelected
        {
            get { return _theme.MenuHover; }
        }

        public override Color MenuItemSelectedGradientBegin
        {
            get { return _theme.MenuHover; }
        }

        public override Color MenuItemSelectedGradientEnd
        {
            get { return _theme.MenuHover; }
        }

        public override Color MenuItemBorder
        {
            get { return _theme.Accent; }
        }

        public override Color MenuBorder
        {
            get { return _theme.MenuBorder; }
        }

        public override Color ToolStripDropDownBackground
        {
            get { return _theme.MenuBg; }
        }

        public override Color ImageMarginGradientBegin
        {
            get { return _theme.MenuBg; }
        }

        public override Color ImageMarginGradientMiddle
        {
            get { return _theme.MenuBg; }
        }

        public override Color ImageMarginGradientEnd
        {
            get { return _theme.MenuBg; }
        }

        public override Color SeparatorDark
        {
            get { return _theme.CardBorder; }
        }

        public override Color SeparatorLight
        {
            get { return _theme.CardBorder; }
        }

        public override Color CheckBackground
        {
            get { return _theme.PresetActiveBg; }
        }

        public override Color CheckSelectedBackground
        {
            get { return _theme.MenuHover; }
        }
    }

    internal sealed class ModernMenuRenderer : ToolStripProfessionalRenderer
    {
        private readonly ThemeColors _theme;

        public ModernMenuRenderer(ThemeColors theme)
            : base(new ModernMenuColorTable(theme))
        {
            _theme = theme != null ? theme : ThemePalettes.Get(ThemePalettes.DefaultPaletteKey, true);
            this.RoundedEdges = false;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (SolidBrush bg = new SolidBrush(_theme.MenuBg))
            {
                e.Graphics.FillRectangle(bg, e.AffectedBounds);
            }
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            Rectangle rect = new Rectangle(0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
            using (Pen borderPen = new Pen(_theme.MenuBorder, 1.0f))
            {
                e.Graphics.DrawRectangle(borderPen, rect);
            }
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle itemRect = new Rectangle(4, 1, Math.Max(1, e.Item.Width - 8), Math.Max(1, e.Item.Height - 2));

            if (e.Item.Selected && e.Item.Enabled)
            {
                using (GraphicsPath path = ModernGraphics.CreateRoundedRect(itemRect, 5))
                using (SolidBrush hoverBrush = new SolidBrush(_theme.MenuHover))
                {
                    e.Graphics.FillPath(hoverBrush, path);
                }
            }
            else
            {
                using (SolidBrush bgBrush = new SolidBrush(_theme.MenuBg))
                {
                    e.Graphics.FillRectangle(bgBrush, new Rectangle(Point.Empty, e.Item.Size));
                }
            }

            ToolStripMenuItem menuItem = e.Item as ToolStripMenuItem;
            if (menuItem != null && !menuItem.Checked && menuItem.Tag is Color)
            {
                Color swatch = (Color)menuItem.Tag;
                float dotSize = 8f;
                float dx = 12f;
                float dy = (e.Item.Height - dotSize) / 2.0f;
                using (SolidBrush dotBrush = new SolidBrush(swatch))
                {
                    e.Graphics.FillEllipse(dotBrush, dx, dy, dotSize, dotSize);
                }
            }
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using (Pen sepPen = new Pen(_theme.CardBorder, 1.0f))
            {
                e.Graphics.DrawLine(sepPen, 10, y, e.Item.Width - 10, y);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            e.TextColor = e.Item.Enabled ? _theme.Text : _theme.MutedText;
            e.TextFormat = e.TextFormat | TextFormatFlags.NoPrefix;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = e.ImageRectangle;

            if (e.Item != null && e.Item.Tag is Color)
            {
                Color swatch = (Color)e.Item.Tag;
                float ringSize = 14f;
                float rx = rect.Left + (rect.Width - ringSize) / 2.0f;
                float ry = rect.Top + (rect.Height - ringSize) / 2.0f;

                using (Pen ringPen = new Pen(_theme.Accent, 1.5f))
                using (SolidBrush dotBrush = new SolidBrush(swatch))
                {
                    e.Graphics.DrawEllipse(ringPen, rx, ry, ringSize, ringSize);
                    e.Graphics.FillEllipse(dotBrush, rx + 3f, ry + 3f, ringSize - 6f, ringSize - 6f);
                }
                return;
            }

            RectangleF pillRect = new RectangleF(rect.Left + 1f, rect.Top + 1f, rect.Width - 2f, rect.Height - 2f);
            using (GraphicsPath path = ModernGraphics.CreateRoundedRect(pillRect, 4f))
            using (SolidBrush bg = new SolidBrush(_theme.PresetActiveBg))
            using (Pen border = new Pen(_theme.Accent, 1.0f))
            {
                e.Graphics.FillPath(bg, path);
                e.Graphics.DrawPath(border, path);
            }

            using (Pen checkPen = new Pen(_theme.Accent, 1.9f))
            {
                checkPen.StartCap = LineCap.Round;
                checkPen.EndCap = LineCap.Round;
                checkPen.LineJoin = LineJoin.Round;
                PointF p1 = new PointF(rect.Left + 4.5f, rect.Top + rect.Height / 2.0f);
                PointF p2 = new PointF(rect.Left + rect.Width / 2.0f - 0.5f, rect.Bottom - 4.5f);
                PointF p3 = new PointF(rect.Right - 4.0f, rect.Top + 4.5f);
                e.Graphics.DrawLines(checkPen, new PointF[] { p1, p2, p3 });
            }
        }
    }
}
