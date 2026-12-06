using System;
using System.Drawing;
using System.IO;
using System.Text;

namespace VictusBattery.TrayApp
{
    public sealed class ThemeColors
    {
        public string PaletteKey;
        public string PaletteDisplayName;
        public bool IsDark;

        public Color Bg;
        public Color CardBg;
        public Color CardBorder;
        public Color InputBg;
        public Color InputHoverBg;
        public Color InputBorder;

        public Color Text;
        public Color MutedText;

        public Color Accent;
        public Color AccentSecondary;
        public Color AccentHover;
        public Color AccentText;

        public Color Emerald;
        public Color Amber;
        public Color Red;

        public Color SecondaryBtnBg;
        public Color SecondaryBtnHover;
        public Color SecondaryBtnBorder;

        public Color MenuBg;
        public Color MenuHover;
        public Color MenuBorder;

        public Color BannerBg;
        public Color BannerBorder;
        public Color BannerText;

        public Color GhostBtnBg;
        public Color GhostBtnHover;
        public Color GhostBtnBorder;
        public Color GhostBtnFore;

        public Color BypassActiveBg;
        public Color BypassActiveHover;
        public Color BypassActiveBorder;
        public Color BypassActiveFore;

        public Color DangerBtnBg;
        public Color DangerBtnHover;
        public Color DangerBtnBorder;
        public Color DangerBtnFore;

        public Color PresetActiveBg;
        public Color PresetActiveHover;
        public Color PresetActiveBorder;
        public Color PresetActiveFore;

        public Color ToggleTrackOff;
        public Color ToggleThumb;
        public Color MarkerColor;
    }

    internal static class ThemeStorage
    {
        private static readonly string ConfigDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "VictusPilLimiter");

        private static readonly string ThemeFilePath = Path.Combine(ConfigDir, "ui-theme.txt");
        private static readonly string PaletteFilePath = Path.Combine(ConfigDir, "ui-palette.txt");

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
                if (!Directory.Exists(ConfigDir))
                {
                    Directory.CreateDirectory(ConfigDir);
                }

                File.WriteAllText(ThemeFilePath, isDark ? "dark" : "light", new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        public static string LoadPalette()
        {
            try
            {
                if (!File.Exists(PaletteFilePath))
                {
                    return ThemePalettes.DefaultPaletteKey;
                }

                string content = File.ReadAllText(PaletteFilePath, Encoding.UTF8);
                return ThemePalettes.NormalizePaletteKey(content);
            }
            catch
            {
            }

            return ThemePalettes.DefaultPaletteKey;
        }

        public static void SavePalette(string paletteKey)
        {
            try
            {
                if (!Directory.Exists(ConfigDir))
                {
                    Directory.CreateDirectory(ConfigDir);
                }

                string normalized = ThemePalettes.NormalizePaletteKey(paletteKey);
                File.WriteAllText(PaletteFilePath, normalized, new UTF8Encoding(false));
            }
            catch
            {
            }
        }
    }

    internal static class ThemePalettes
    {
        public const string DefaultPaletteKey = "omen";

        private static readonly string[] Keys = new string[]
        {
            "omen",
            "cobalt",
            "emerald",
            "violet"
        };

        private static readonly string[] ShortNames = new string[]
        {
            "OMEN",
            "Cobalt",
            "Emerald",
            "Violet"
        };

        private static readonly string[] FullNames = new string[]
        {
            "OMEN Crimson & Obsidian",
            "Victus Cobalt & Electric Cyan",
            "Emerald Carbon",
            "Hyper Violet & Plasma Cyan"
        };

        public static string[] PaletteKeys
        {
            get { return Keys; }
        }

        public static string[] PaletteShortNames
        {
            get { return ShortNames; }
        }

        public static string[] PaletteFullNames
        {
            get { return FullNames; }
        }

        public static string NormalizePaletteKey(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return DefaultPaletteKey;
            }

            string trimmed = key.Trim().ToLowerInvariant();
            for (int i = 0; i < Keys.Length; i++)
            {
                if (string.Equals(Keys[i], trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    return Keys[i];
                }
            }

            return DefaultPaletteKey;
        }

        public static int GetPaletteIndex(string key)
        {
            string norm = NormalizePaletteKey(key);
            for (int i = 0; i < Keys.Length; i++)
            {
                if (string.Equals(Keys[i], norm, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return 0;
        }

        public static string GetKeyByIndex(int index)
        {
            if (index >= 0 && index < Keys.Length)
            {
                return Keys[index];
            }
            return DefaultPaletteKey;
        }

        public static ThemeColors Get(string paletteKey, bool isDark)
        {
            string norm = NormalizePaletteKey(paletteKey);

            if (norm == "cobalt")
            {
                return isDark ? CreateCobaltDark() : CreateCobaltLight();
            }

            if (norm == "emerald")
            {
                return isDark ? CreateEmeraldDark() : CreateEmeraldLight();
            }

            if (norm == "violet")
            {
                return isDark ? CreateVioletDark() : CreateVioletLight();
            }

            return isDark ? CreateOmenDark() : CreateOmenLight();
        }

        private static ThemeColors CreateOmenDark()
        {
            ThemeColors c = BuildBase(
                "omen", "OMEN Crimson & Obsidian", true,
                Hex(0x0B0D12), Hex(0x141821), Hex(0x252C3D), Hex(0x0F131B),
                Hex(0xF3F5F9), Hex(0x8E99B0),
                Hex(0xFF2E54), Hex(0xFF6B4A), Hex(0xFF4769), Hex(0xFFFFFF),
                Hex(0x10E88A), Hex(0xFFB020), Hex(0xFF4D5E));
            return c;
        }

        private static ThemeColors CreateOmenLight()
        {
            ThemeColors c = BuildBase(
                "omen", "OMEN Crimson & Obsidian", false,
                Hex(0xF6F7FA), Hex(0xFFFFFF), Hex(0xDCE1EB), Hex(0xF2F4F8),
                Hex(0x111520), Hex(0x5F6B82),
                Hex(0xE11D48), Hex(0xF43F5E), Hex(0xBE123C), Hex(0xFFFFFF),
                Hex(0x059669), Hex(0xD97706), Hex(0xDC2626));
            return c;
        }

        private static ThemeColors CreateCobaltDark()
        {
            ThemeColors c = BuildBase(
                "cobalt", "Victus Cobalt & Electric Cyan", true,
                Hex(0x090E1A), Hex(0x11192B), Hex(0x22314F), Hex(0x0C1322),
                Hex(0xF1F5F9), Hex(0x8FA3C2),
                Hex(0x2563EB), Hex(0x00E5FF), Hex(0x3B82F6), Hex(0xFFFFFF),
                Hex(0x22C55E), Hex(0xF59E0B), Hex(0xEF4444));
            return c;
        }

        private static ThemeColors CreateCobaltLight()
        {
            ThemeColors c = BuildBase(
                "cobalt", "Victus Cobalt & Electric Cyan", false,
                Hex(0xF2F6FC), Hex(0xFFFFFF), Hex(0xD3DFEE), Hex(0xF6F9FD),
                Hex(0x0F172A), Hex(0x64748B),
                Hex(0x1D4ED8), Hex(0x0284C7), Hex(0x1E40AF), Hex(0xFFFFFF),
                Hex(0x15803D), Hex(0xB45309), Hex(0xDC2626));
            return c;
        }

        private static ThemeColors CreateEmeraldDark()
        {
            ThemeColors c = BuildBase(
                "emerald", "Emerald Carbon", true,
                Hex(0x0A0D0C), Hex(0x121917), Hex(0x21332D), Hex(0x0E1412),
                Hex(0xF0F7F4), Hex(0x8BA89E),
                Hex(0x00E676), Hex(0x00BFA5), Hex(0x26EE8E), Hex(0x071A11),
                Hex(0x00E676), Hex(0xFFB300), Hex(0xFF5252));
            return c;
        }

        private static ThemeColors CreateEmeraldLight()
        {
            ThemeColors c = BuildBase(
                "emerald", "Emerald Carbon", false,
                Hex(0xF3F8F5), Hex(0xFFFFFF), Hex(0xCFE2D8), Hex(0xF4FAF6),
                Hex(0x0D1F17), Hex(0x547366),
                Hex(0x047857), Hex(0x0D9488), Hex(0x065F46), Hex(0xFFFFFF),
                Hex(0x059669), Hex(0xB45309), Hex(0xDC2626));
            return c;
        }

        private static ThemeColors CreateVioletDark()
        {
            ThemeColors c = BuildBase(
                "violet", "Hyper Violet & Plasma Cyan", true,
                Hex(0x0C0A15), Hex(0x161326), Hex(0x2D264A), Hex(0x110E1E),
                Hex(0xF4F2FA), Hex(0x9B93B8),
                Hex(0x8B5CF6), Hex(0x38BDF8), Hex(0x9F7AEA), Hex(0xFFFFFF),
                Hex(0x34D399), Hex(0xFBBF24), Hex(0xF87171));
            return c;
        }

        private static ThemeColors CreateVioletLight()
        {
            ThemeColors c = BuildBase(
                "violet", "Hyper Violet & Plasma Cyan", false,
                Hex(0xF6F5FC), Hex(0xFFFFFF), Hex(0xDBD6F0), Hex(0xF8F7FD),
                Hex(0x18122B), Hex(0x696088),
                Hex(0x6D28D9), Hex(0x0284C7), Hex(0x5B21B6), Hex(0xFFFFFF),
                Hex(0x059669), Hex(0xB45309), Hex(0xDC2626));
            return c;
        }

        private static ThemeColors BuildBase(
            string key,
            string displayName,
            bool isDark,
            Color bg,
            Color cardBg,
            Color cardBorder,
            Color inputBg,
            Color text,
            Color muted,
            Color accent,
            Color accentSecondary,
            Color accentHover,
            Color accentText,
            Color emerald,
            Color amber,
            Color red)
        {
            ThemeColors c = new ThemeColors();
            c.PaletteKey = key;
            c.PaletteDisplayName = displayName;
            c.IsDark = isDark;

            c.Bg = bg;
            c.CardBg = cardBg;
            c.CardBorder = cardBorder;
            c.InputBg = inputBg;
            c.InputHoverBg = isDark ? Blend(inputBg, cardBorder, 0.45) : Blend(inputBg, cardBorder, 0.35);
            c.InputBorder = isDark ? Blend(cardBorder, text, 0.10) : Blend(cardBorder, muted, 0.14);

            c.Text = text;
            c.MutedText = muted;

            c.Accent = accent;
            c.AccentSecondary = accentSecondary;
            c.AccentHover = accentHover;
            c.AccentText = accentText;

            c.Emerald = emerald;
            c.Amber = amber;
            c.Red = red;

            c.SecondaryBtnBg = isDark ? Blend(cardBg, cardBorder, 0.45) : Blend(cardBg, bg, 0.72);
            c.SecondaryBtnHover = isDark ? Blend(cardBg, cardBorder, 0.78) : Blend(cardBg, cardBorder, 0.42);
            c.SecondaryBtnBorder = isDark ? Blend(cardBorder, text, 0.12) : cardBorder;

            c.MenuBg = isDark ? Blend(cardBg, bg, 0.18) : cardBg;
            c.MenuHover = isDark ? Blend(cardBg, accent, 0.22) : Blend(cardBg, accent, 0.12);
            c.MenuBorder = isDark ? Blend(cardBorder, accent, 0.18) : cardBorder;

            c.BannerBg = isDark ? Blend(cardBg, accent, 0.14) : Blend(cardBg, accent, 0.08);
            c.BannerBorder = isDark ? Blend(cardBorder, accent, 0.48) : Blend(cardBorder, accent, 0.45);
            c.BannerText = isDark ? Blend(text, accentSecondary, 0.18) : Blend(text, accent, 0.25);

            c.GhostBtnBg = isDark ? Blend(cardBg, bg, 0.25) : Blend(bg, cardBg, 0.55);
            c.GhostBtnHover = isDark ? Blend(cardBg, cardBorder, 0.50) : Blend(bg, cardBorder, 0.45);
            c.GhostBtnBorder = cardBorder;
            c.GhostBtnFore = muted;

            c.BypassActiveBg = isDark ? Blend(cardBg, amber, 0.26) : Blend(cardBg, amber, 0.16);
            c.BypassActiveHover = isDark ? Blend(cardBg, amber, 0.36) : Blend(cardBg, amber, 0.24);
            c.BypassActiveBorder = amber;
            c.BypassActiveFore = isDark ? Hex(0xFFF7E6) : Blend(text, amber, 0.55);

            c.DangerBtnBg = isDark ? Blend(red, Hex(0x000000), 0.18) : red;
            c.DangerBtnHover = isDark ? red : Blend(red, Hex(0x000000), 0.14);
            c.DangerBtnBorder = isDark ? Blend(red, Hex(0xFFFFFF), 0.15) : Blend(red, Hex(0x000000), 0.18);
            c.DangerBtnFore = Color.White;

            c.PresetActiveBg = isDark ? Blend(cardBg, accent, 0.20) : Blend(cardBg, accent, 0.11);
            c.PresetActiveHover = isDark ? Blend(cardBg, accent, 0.28) : Blend(cardBg, accent, 0.17);
            c.PresetActiveBorder = accent;
            c.PresetActiveFore = isDark ? Blend(accent, Color.White, 0.22) : accent;

            c.ToggleTrackOff = isDark ? Blend(inputBg, cardBorder, 0.42) : Blend(inputBg, cardBorder, 0.45);
            c.ToggleThumb = isDark ? Hex(0xE2E8F0) : Hex(0x64748B);
            c.MarkerColor = isDark ? Color.FromArgb(235, 255, 255, 255) : Color.FromArgb(225, text.R, text.G, text.B);

            return c;
        }

        private static Color Hex(int rgb)
        {
            return Color.FromArgb(
                255,
                (rgb >> 16) & 0xFF,
                (rgb >> 8) & 0xFF,
                rgb & 0xFF);
        }

        public static Color Blend(Color a, Color b, double amountB)
        {
            if (amountB <= 0.0)
            {
                return a;
            }
            if (amountB >= 1.0)
            {
                return b;
            }

            double amountA = 1.0 - amountB;
            int r = ClampByte((int)Math.Round(a.R * amountA + b.R * amountB));
            int g = ClampByte((int)Math.Round(a.G * amountA + b.G * amountB));
            int bl = ClampByte((int)Math.Round(a.B * amountA + b.B * amountB));
            return Color.FromArgb(255, r, g, bl);
        }

        private static int ClampByte(int value)
        {
            if (value < 0)
            {
                return 0;
            }
            if (value > 255)
            {
                return 255;
            }
            return value;
        }
    }
}
