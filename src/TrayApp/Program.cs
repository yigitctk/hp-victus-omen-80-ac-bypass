using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace VictusBattery.TrayApp
{
    internal static class Program
    {
        private const string SingleInstanceMutexName = @"Local\VictusPilKontrolSingleInstance";
        private const string ShowWindowEventName = @"Local\VictusPilKontrolShowEvent";

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static int Main(string[] args)
        {
            TryEnableDpiAwareness();

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string screenshotPath = null;
            string themeArg = null;
            string langArg = null;
            string paletteArg = null;
            bool startMinimized = false;

            ParseArgs(args, out screenshotPath, out themeArg, out langArg, out paletteArg, out startMinimized);

            if (!string.IsNullOrEmpty(screenshotPath))
            {
                bool isDark = ThemeStorage.LoadIsDark();
                if (!string.IsNullOrEmpty(themeArg))
                {
                    if (string.Equals(themeArg, "light", StringComparison.OrdinalIgnoreCase))
                    {
                        isDark = false;
                    }
                    else if (string.Equals(themeArg, "dark", StringComparison.OrdinalIgnoreCase))
                    {
                        isDark = true;
                    }
                }

                string paletteKey = !string.IsNullOrEmpty(paletteArg)
                    ? ThemePalettes.NormalizePaletteKey(paletteArg)
                    : ThemeStorage.LoadPalette();

                string langCode = !string.IsNullOrEmpty(langArg)
                    ? Loc.NormalizeCode(langArg)
                    : Loc.CurrentLanguage;

                try
                {
                    MainForm.CaptureScreenshot(screenshotPath, isDark, langCode, paletteKey);
                    return 0;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(ex.ToString());
                    return 1;
                }
            }

            Loc.Initialize();

            bool createdNew;
            using (Mutex singleInstanceMutex = new Mutex(true, SingleInstanceMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    if (!startMinimized)
                    {
                        SignalExistingInstance();
                    }

                    return 0;
                }

                using (TrayApplicationContext context = new TrayApplicationContext(startMinimized))
                {
                    Application.Run(context);
                }

                GC.KeepAlive(singleInstanceMutex);
            }

            return 0;
        }

        private static void TryEnableDpiAwareness()
        {
            try
            {
                SetProcessDPIAware();
            }
            catch
            {
                // Best-effort DPI awareness on older Windows builds.
            }
        }

        private static void ParseArgs(
            string[] args,
            out string screenshotPath,
            out string themeArg,
            out string langArg,
            out string paletteArg,
            out bool startMinimized)
        {
            screenshotPath = null;
            themeArg = null;
            langArg = null;
            paletteArg = null;
            startMinimized = false;

            if (args == null)
            {
                return;
            }

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.IsNullOrEmpty(arg))
                {
                    continue;
                }

                if (string.Equals(arg, "--minimized", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(arg, "-minimized", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(arg, "/minimized", StringComparison.OrdinalIgnoreCase))
                {
                    startMinimized = true;
                }
                else if (string.Equals(arg, "--screenshot", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "-screenshot", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "/screenshot", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 < args.Length)
                    {
                        screenshotPath = args[++i];
                    }
                }
                else if (arg.StartsWith("--screenshot=", StringComparison.OrdinalIgnoreCase))
                {
                    screenshotPath = arg.Substring("--screenshot=".Length);
                }
                else if (string.Equals(arg, "--theme", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "-theme", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "/theme", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 < args.Length)
                    {
                        themeArg = args[++i];
                    }
                }
                else if (arg.StartsWith("--theme=", StringComparison.OrdinalIgnoreCase))
                {
                    themeArg = arg.Substring("--theme=".Length);
                }
                else if (string.Equals(arg, "--lang", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "-lang", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "/lang", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 < args.Length)
                    {
                        langArg = args[++i];
                    }
                }
                else if (arg.StartsWith("--lang=", StringComparison.OrdinalIgnoreCase))
                {
                    langArg = arg.Substring("--lang=".Length);
                }
                else if (string.Equals(arg, "--palette", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "-palette", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "/palette", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 < args.Length)
                    {
                        paletteArg = args[++i];
                    }
                }
                else if (arg.StartsWith("--palette=", StringComparison.OrdinalIgnoreCase))
                {
                    paletteArg = arg.Substring("--palette=".Length);
                }
            }
        }

        private static void SignalExistingInstance()
        {
            try
            {
                using (EventWaitHandle showEvent = EventWaitHandle.OpenExisting(ShowWindowEventName))
                {
                    showEvent.Set();
                }
            }
            catch
            {
                MessageBox.Show(
                    Loc.T("AlreadyRunningMsg"),
                    Loc.T("AppTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }
    }
}
