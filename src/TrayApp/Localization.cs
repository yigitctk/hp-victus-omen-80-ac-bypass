using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace VictusBattery.TrayApp
{
    internal static class Loc
    {
        private static readonly string LangDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "VictusPilLimiter");

        private static readonly string LangFilePath = Path.Combine(LangDir, "ui-lang.txt");

        private static readonly string[] SupportedCodes = new string[] { "en", "tr", "de", "es", "fr", "pt" };
        private static readonly string[] DisplayCodes = new string[] { "EN", "TR", "DE", "ES", "FR", "PT" };

        private static readonly object SyncLock = new object();
        private static readonly Dictionary<string, Dictionary<string, string>> Tables = BuildTables();

        private static bool _initialized;
        private static string _currentLanguage = "en";

        public static event EventHandler LanguageChanged;

        public static string[] SupportedLanguageCodes
        {
            get { return SupportedCodes; }
        }

        public static string[] LanguageDisplayCodes
        {
            get { return DisplayCodes; }
        }

        public static string CurrentLanguage
        {
            get
            {
                EnsureInitialized();
                return _currentLanguage;
            }
        }

        public static void Initialize()
        {
            EnsureInitialized();
        }

        public static int GetLanguageIndex(string code)
        {
            string norm = NormalizeCode(code);
            for (int i = 0; i < SupportedCodes.Length; i++)
            {
                if (string.Equals(SupportedCodes[i], norm, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return 0;
        }

        public static string GetCodeByIndex(int index)
        {
            if (index >= 0 && index < SupportedCodes.Length)
            {
                return SupportedCodes[index];
            }
            return "en";
        }

        public static void SetLanguage(string code, bool persist)
        {
            string normalized = NormalizeCode(code);
            bool changed;

            lock (SyncLock)
            {
                if (!_initialized)
                {
                    _initialized = true;
                }

                changed = !string.Equals(_currentLanguage, normalized, StringComparison.OrdinalIgnoreCase);
                _currentLanguage = normalized;
            }

            if (persist)
            {
                SavePersistedLanguage(normalized);
            }

            if (changed)
            {
                EventHandler handler = LanguageChanged;
                if (handler != null)
                {
                    handler(null, EventArgs.Empty);
                }
            }
        }

        public static string T(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            EnsureInitialized();

            string lang = _currentLanguage;
            Dictionary<string, string> table;
            string value;

            if (Tables.TryGetValue(lang, out table) && table.TryGetValue(key, out value))
            {
                return value;
            }

            Dictionary<string, string> fallback;
            if (Tables.TryGetValue("en", out fallback) && fallback.TryGetValue(key, out value))
            {
                return value;
            }

            return key;
        }

        public static string F(string key, params object[] args)
        {
            string template = T(key);
            if (args == null || args.Length == 0)
            {
                return template;
            }

            return string.Format(CultureInfo.InvariantCulture, template, args);
        }

        public static string FormatPercent(int percentage)
        {
            return F("PctFormat", percentage);
        }

        private static void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            lock (SyncLock)
            {
                if (_initialized)
                {
                    return;
                }

                string detected = LoadPersistedLanguage();
                if (detected == null)
                {
                    detected = DetectSystemLanguage();
                }

                _currentLanguage = NormalizeCode(detected);
                _initialized = true;
            }
        }

        private static string LoadPersistedLanguage()
        {
            try
            {
                if (!File.Exists(LangFilePath))
                {
                    return null;
                }

                string content = File.ReadAllText(LangFilePath, Encoding.UTF8);
                if (string.IsNullOrEmpty(content))
                {
                    return null;
                }

                string trimmed = content.Trim().ToLowerInvariant();
                if (IsSupported(trimmed))
                {
                    return trimmed;
                }
            }
            catch
            {
            }

            return null;
        }

        private static void SavePersistedLanguage(string code)
        {
            try
            {
                if (!Directory.Exists(LangDir))
                {
                    Directory.CreateDirectory(LangDir);
                }

                File.WriteAllText(LangFilePath, code, new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        private static string DetectSystemLanguage()
        {
            try
            {
                string twoLetter = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                if (!string.IsNullOrEmpty(twoLetter))
                {
                    string lower = twoLetter.ToLowerInvariant();
                    if (IsSupported(lower))
                    {
                        return lower;
                    }
                }
            }
            catch
            {
            }

            return "en";
        }

        public static string NormalizeCode(string code)
        {
            if (string.IsNullOrEmpty(code))
            {
                return "en";
            }

            string trimmed = code.Trim().ToLowerInvariant();
            if (trimmed.Length > 2 && (trimmed[2] == '-' || trimmed[2] == '_'))
            {
                trimmed = trimmed.Substring(0, 2);
            }

            return IsSupported(trimmed) ? trimmed : "en";
        }

        private static bool IsSupported(string code)
        {
            for (int i = 0; i < SupportedCodes.Length; i++)
            {
                if (string.Equals(SupportedCodes[i], code, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static Dictionary<string, Dictionary<string, string>> BuildTables()
        {
            Dictionary<string, Dictionary<string, string>> all = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            all["en"] = BuildEn();
            all["tr"] = BuildTr();
            all["de"] = BuildDe();
            all["es"] = BuildEs();
            all["fr"] = BuildFr();
            all["pt"] = BuildPt();
            return all;
        }

        private static Dictionary<string, string> BuildEn()
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.Ordinal);
            d["AppTitle"] = "HP Victus Battery Control Center";
            d["AppSubtitle"] = "Hardware-Level ACPI/WMI Charge Limiter";
            d["AlreadyRunningMsg"] = "HP Victus Battery Control Center is already running in the system tray.\nClick the battery icon in the bottom-right corner to open the window.";
            d["ThemeToLight"] = "Light Theme";
            d["ThemeToDark"] = "Dark Theme";
            d["ThemeTooltip"] = "Switch between light and dark interface themes.";
            d["LangTooltip"] = "Select interface language.";
            d["PaletteTooltip"] = "Select color palette.";
            d["PctFormat"] = "{0}%";

            d["BadgeConnecting"] = "CONNECTING...";
            d["BadgeDisconnected"] = "SERVICE DISCONNECTED";
            d["BadgeSbis"] = "PROTECTION ACTIVE • SBIS";
            d["BadgeSbtc"] = "HOLD MODE • SBTC";
            d["BadgeTravel"] = "TRAVEL MODE (100%)";
            d["BadgeNormal"] = "NORMAL CHARGING";

            d["Card1Header"] = "LIVE BATTERY & POWER STATUS";
            d["PowerWaiting"] = "Waiting for status...";
            d["StatusChecking"] = "Checking service status...";
            d["PowerOffline"] = "Service offline";
            d["StatusOffline"] = "Background service is not running. You can install & start it below.";
            d["PowerNoBattery"] = "Battery not detected";
            d["StatusNoBattery"] = "AC adapter connected, battery cell not detected.";
            d["PowerAcConnected"] = "AC Adapter Connected";
            d["PowerOnBattery"] = "On Battery Power";
            d["StatusSbis"] = "Charging Inhibited • Full AC Pass-Through Performance ({0:F1} W)";
            d["StatusSbtc"] = "Hold Mode (SBTC) • Charging Paused ({0:F1} W)";
            d["StatusCharging"] = "Charging (+{0:F1} W)";
            d["StatusDischarging"] = "Discharging (-{0:F1} W)";
            d["StatusAcIdle"] = "AC Adapter Connected • Charging Idle (0.0 W)";
            d["CellVoltage"] = "VOLTAGE";
            d["CellCapacity"] = "CAPACITY";
            d["CellFirmware"] = "FIRMWARE MODE";
            d["CellHealth"] = "CYCLES / HEALTH";
            d["FwUnsupported"] = "Unsupported / Unreadable";
            d["FwSbis"] = "SBIS (4) - Charge Inhibited";
            d["FwSbtc"] = "SBTC (3) - Hold Mode";
            d["FwAuto"] = "Normal (0) - Auto";
            d["HealthFormat"] = "{0:F0}% Health";
            d["CyclesHealthFormat"] = "{0} Cycles • {1}";

            d["BannerAboveThreshold"] = "Battery is above the {0}% limit, so charging current is cut to 0.0 W and the laptop runs at full performance directly on AC power. Once unplugged and discharged below {0}%, it will stop at {0}% on future charges.";

            d["Card2Header"] = "CHARGE LIMIT SETTINGS";
            d["ChkEnabled"] = "Enable Battery Charge Limit (Recommended)";
            d["ChkEnabledTooltip"] = "When enabled, charging is stopped at your upper limit at the hardware level.";
            d["PresetLabel"] = "Quick Presets";
            d["Preset70"] = "70% Max Life";
            d["Preset70Tooltip"] = "Maximum battery lifespan for continuous desktop AC use (Stop: 70%, Resume: 65%).";
            d["Preset80"] = "80% Recommended";
            d["Preset80Tooltip"] = "Ideal balance between battery lifespan and portability (Stop: 80%, Resume: 75%).";
            d["Preset90"] = "90% Extended";
            d["Preset90Tooltip"] = "For days when you need longer unplugged runtime (Stop: 90%, Resume: 85%).";
            d["StopThresholdLabel"] = "Stop Charging At (%)";
            d["StopThresholdTooltip"] = "Charging stops at hardware level when battery reaches this percentage. 80% is recommended for daily use.";
            d["StartThresholdLabel"] = "Resume Charging Below (%)";
            d["StartThresholdTooltip"] = "Charging resumes when battery drops below this value (must be at least 2% below Stop threshold).";
            d["OffModeLabel"] = "While Powered Off (Off-Mode)";
            d["OffModeItemInhibit"] = "Block Charging (SBIS - Recommended)";
            d["OffModeItemHold"] = "Hold Mode (SBTC)";
            d["OffModeItemAuto"] = "Normal (Auto)";
            d["OffModeTooltip"] = "Battery protection behavior while PC is powered off or sleeping:\n• SBIS (Recommended): Completely inhibits charging, preserves limit even when powered off.\n• SBTC: Keeps charging in hold mode.\n• Auto: Reverts to factory default charging behavior.";
            d["OffModeHint"] = "Tip: Keep SBIS selected — full AC performance when plugged in, preserves limit even when off.";
            d["BtnSave"] = "Save & Apply";
            d["BtnTravel"] = "Charge to 100% Once (Travel Mode)";
            d["BtnTravelCancel"] = "Cancel Travel Mode";
            d["BtnTravelTooltip"] = "Charges battery to 100% for a single trip. Reverts to your normal limit after unplugging or completing the cycle.";

            d["FeedbackPresetSelected"] = "Preset selected — click Save & Apply to apply.";
            d["FeedbackUnsaved"] = "You have unsaved changes.";
            d["FeedbackThresholdError"] = "Stop threshold must be at least 2% higher than Resume threshold.";
            d["FeedbackApplying"] = "Applying settings...";
            d["FeedbackSaved"] = "Settings saved and applied to hardware.";
            d["FeedbackSendError"] = "Could not send settings to the service.";
            d["FeedbackTravelEnabling"] = "Enabling travel mode...";
            d["FeedbackTravelCanceling"] = "Canceling travel mode...";
            d["FeedbackTravelEnabled"] = "Travel mode active: Battery will charge to 100% for this cycle.";
            d["FeedbackTravelDisabled"] = "Travel mode disabled: Normal charge limit is active.";
            d["FeedbackOpFailed"] = "Operation failed.";
            d["FeedbackReapplying"] = "Re-applying hardware policy...";
            d["FeedbackReapplied"] = "Current policy re-applied to hardware.";
            d["FeedbackCmdFailed"] = "Could not execute command.";

            d["Card3Header"] = "SERVICE STATUS & SHORTCUTS";
            d["ServiceDisconnected"] = "Service Status: Disconnected / Not Installed";
            d["ServiceNotResponding"] = "Background service is not responding.";
            d["ServiceActive"] = "Service Status: Active & Running (SYSTEM)";
            d["ServiceMonitoringActive"] = "Monitoring active.";
            d["LastCheckFormat"] = "Last check: {0}";
            d["BtnInstallService"] = "Install & Start Service (Admin)";
            d["BtnApplyNow"] = "Apply Policy Now";
            d["BtnHideToTray"] = "Hide to Tray";
            d["ServiceExeMissing"] = "VictusBatteryService.exe not found!";
            d["ExpectedLocation"] = "Expected location: {0}";
            d["ServiceInstalling"] = "Installing and starting service...";
            d["AdminCancelled"] = "Administrator elevation was cancelled by user.";
            d["ServiceInstallFailed"] = "Service installation could not be completed.";
            d["ServiceInstallExitCode"] = "Service installer returned error code ({0}).";
            d["ServiceInstalledWaiting"] = "Service installed, waiting for connection...";

            d["TrayOpen"] = "Open Control Panel";
            d["TrayToggleProtection"] = "Enable / Disable {0}% Battery Limit";
            d["TrayTravelModeStart"] = "Charge to 100% Once (Travel Mode)";
            d["TrayTravelModeCancel"] = "Cancel Travel Mode (Normal Limit)";
            d["TrayExit"] = "Exit (Service Keeps Running)";
            d["TooltipDisconnected"] = "Victus Battery: Service Disconnected";
            d["TooltipSbis"] = "Victus Battery: {0} | Protection Active (SBIS)";
            d["TooltipSbtc"] = "Victus Battery: {0} | Hold Mode (SBTC)";
            d["TooltipTravel"] = "Victus Battery: {0} | Travel Mode (100%)";
            d["TooltipLimit"] = "Victus Battery: {0} | Limit {1}%";
            d["TooltipNormal"] = "Victus Battery: {0} | Normal Charging";
            d["BalloonTitle"] = "HP Victus Battery Control";
            d["BalloonServiceNotRunning"] = "Service is not running. You can start it from the control panel.";
            d["BalloonConfigFailed"] = "Could not update settings.";
            d["BalloonTravelFailed"] = "Could not toggle travel mode.";
            d["BalloonIpcFailed"] = "Could not communicate with the service.";
            return d;
        }

        private static Dictionary<string, string> BuildTr()
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.Ordinal);
            d["AppTitle"] = "HP Victus Pil Koruma Merkezi";
            d["AppSubtitle"] = "Donanım Seviyesi ACPI/WMI Şarj Sınırlayıcı";
            d["AlreadyRunningMsg"] = "HP Victus Pil Koruma Merkezi zaten sistem tepsisinde çalışıyor.\nSağ alt köşedeki pil ikonuna tıklayarak pencereyi açabilirsiniz.";
            d["ThemeToLight"] = "Açık Tema";
            d["ThemeToDark"] = "Koyu Tema";
            d["ThemeTooltip"] = "Açık ve koyu arayüz teması arasında geçiş yapar.";
            d["LangTooltip"] = "Arayüz dilini seçin.";
            d["PaletteTooltip"] = "Renk paletini seçin.";
            d["PctFormat"] = "%{0}";

            d["BadgeConnecting"] = "BAĞLANIYOR...";
            d["BadgeDisconnected"] = "SERVİS BAĞLI DEĞİL";
            d["BadgeSbis"] = "KORUMA AKTİF • SBIS";
            d["BadgeSbtc"] = "TUTMA MODU • SBTC";
            d["BadgeTravel"] = "YOLCULUK MODU (%100)";
            d["BadgeNormal"] = "NORMAL ŞARJ";

            d["Card1Header"] = "CANLI PİL VE GÜÇ DURUMU";
            d["PowerWaiting"] = "Durum bekleniyor...";
            d["StatusChecking"] = "Servis durumu kontrol ediliyor...";
            d["PowerOffline"] = "Servis çevrimdışı";
            d["StatusOffline"] = "Arka plan servisi çalışmıyor. Aşağıdan servisi kurup başlatabilirsiniz.";
            d["PowerNoBattery"] = "Pil algılanamadı";
            d["StatusNoBattery"] = "AC adaptör bağlı, pil hücresi algılanmıyor.";
            d["PowerAcConnected"] = "AC Adaptör Bağlı";
            d["PowerOnBattery"] = "Pilde Çalışıyor";
            d["StatusSbis"] = "Şarj Engellendi • Doğrudan AC Adaptörden Tam Performans ({0:F1} W)";
            d["StatusSbtc"] = "Tutma Modu (SBTC) • Şarj Duraklatıldı ({0:F1} W)";
            d["StatusCharging"] = "Şarj Oluyor (+{0:F1} W)";
            d["StatusDischarging"] = "Pilde Çalışıyor (-{0:F1} W)";
            d["StatusAcIdle"] = "AC Adaptör Bağlı • Şarj Boşta (0.0 W)";
            d["CellVoltage"] = "VOLTAJ";
            d["CellCapacity"] = "KAPASİTE";
            d["CellFirmware"] = "FIRMWARE MODU";
            d["CellHealth"] = "PİL DÖNGÜSÜ / SAĞLIK";
            d["FwUnsupported"] = "Desteklenmiyor / Okunamadı";
            d["FwSbis"] = "SBIS (4) - Şarj Kesildi";
            d["FwSbtc"] = "SBTC (3) - Tutma Modu";
            d["FwAuto"] = "Normal (0) - Auto";
            d["HealthFormat"] = "%{0:F0} Sağlık";
            d["CyclesHealthFormat"] = "{0} Döngü • {1}";

            d["BannerAboveThreshold"] = "Pil şu an %{0} sınırının üzerinde olduğu için şarj akımı 0.0 W'a kesildi ve cihaz tam performansla adaptörden besleniyor. Şarj kablosunu bir kez çıkarıp pil %{0} altına indiğinde tekrar taktığınızda bir daha %{0}'i geçmeyecektir.";

            d["Card2Header"] = "ŞARJ SINIRI AYARLARI";
            d["ChkEnabled"] = "Pil Şarj Sınırlaması Aktif (Önerilen)";
            d["ChkEnabledTooltip"] = "Etkinleştirildiğinde pil belirttiğiniz üst sınırda donanım seviyesinde durdurulur.";
            d["PresetLabel"] = "Hızlı Profil";
            d["Preset70"] = "%70 Maks. Ömür";
            d["Preset70Tooltip"] = "Masada sürekli prizde kullanım için en uzun pil ömrü profili (Durdur: %70, Başlat: %65).";
            d["Preset80"] = "%80 Önerilen";
            d["Preset80Tooltip"] = "Pil ömrü ve taşınabilirlik arasında ideal denge profili (Durdur: %80, Başlat: %75).";
            d["Preset90"] = "%90 Uzun Kullanım";
            d["Preset90Tooltip"] = "Pilde daha uzun çalışma süresi gerektiren günler için profil (Durdur: %90, Başlat: %85).";
            d["StopThresholdLabel"] = "Şarjı Durdurma Sınırı (%)";
            d["StopThresholdTooltip"] = "Pil yüzdesi bu değere ulaştığında şarj donanım seviyesinde durdurulur. Günlük kullanım için %80 önerilir.";
            d["StartThresholdLabel"] = "Yeniden Başlatma Sınırı (%)";
            d["StartThresholdTooltip"] = "Pil bu değerin altına düştüğünde şarj yeniden başlatılır (Durdurma sınırından en az %2 düşük olmalıdır).";
            d["OffModeLabel"] = "Bilgisayar Kapalıyken (Off-Mode)";
            d["OffModeItemInhibit"] = "Şarjı Tam Kes (SBIS - Önerilen)";
            d["OffModeItemHold"] = "Tutma Modu (SBTC)";
            d["OffModeItemAuto"] = "Normal (Auto)";
            d["OffModeTooltip"] = "Bilgisayar kapalı veya uyku modundayken pil koruma davranışı:\n• SBIS (Önerilen): Şarjı tamamen keser, kapalıyken de sınırı korur.\n• SBTC: Şarjı tutma modunda bekletir.\n• Auto: Normal fabrika şarj davranışına döner.";
            d["OffModeHint"] = "Öneri: SBIS seçili kalsın — prizde tam performans verir, kapalıyken de sınırı korur.";
            d["BtnSave"] = "Ayarları Kaydet ve Uygula";
            d["BtnTravel"] = "1 Kez %100 Doldur (Yolculuk Modu)";
            d["BtnTravelCancel"] = "Yolculuk Modunu İptal Et";
            d["BtnTravelTooltip"] = "Bir defalık yolculuk için pili %100'e kadar doldurur. Prizden çıkarıp tekrar taktığınızda veya döngü tamamlandığında normal sınıra döner.";

            d["FeedbackPresetSelected"] = "Profil seçildi — uygulamak için Kaydet'e basın.";
            d["FeedbackUnsaved"] = "Kaydedilmemiş değişiklikler var.";
            d["FeedbackThresholdError"] = "Durdurma sınırı, yeniden başlatma sınırından en az %2 yüksek olmalıdır.";
            d["FeedbackApplying"] = "Ayarlar uygulanıyor...";
            d["FeedbackSaved"] = "Ayarlar kaydedildi ve donanıma uygulandı.";
            d["FeedbackSendError"] = "Ayarlar servise gönderilemedi.";
            d["FeedbackTravelEnabling"] = "Yolculuk modu etkinleştiriliyor...";
            d["FeedbackTravelCanceling"] = "Yolculuk modu iptal ediliyor...";
            d["FeedbackTravelEnabled"] = "Yolculuk modu aktif: Pil bu döngüde %100'e kadar dolacak.";
            d["FeedbackTravelDisabled"] = "Yolculuk modu kapatıldı: Normal koruma sınırı aktif.";
            d["FeedbackOpFailed"] = "İşlem başarısız.";
            d["FeedbackReapplying"] = "Donanım politikası yeniden uygulanıyor...";
            d["FeedbackReapplied"] = "Mevcut politika donanıma yeniden uygulandı.";
            d["FeedbackCmdFailed"] = "Komut uygulanamadı.";

            d["Card3Header"] = "SERVİS DURUMU VE KISAYOLLAR";
            d["ServiceDisconnected"] = "Servis Durumu: Bağlı Değil / Kurulu Değil";
            d["ServiceNotResponding"] = "Arka plan servisi yanıt vermiyor.";
            d["ServiceActive"] = "Servis Durumu: Aktif ve Çalışıyor (SYSTEM)";
            d["ServiceMonitoringActive"] = "İzleme aktif.";
            d["LastCheckFormat"] = "Son kontrol: {0}";
            d["BtnInstallService"] = "Servisi Kur ve Başlat (Yönetici İzni)";
            d["BtnApplyNow"] = "Şimdi Yeniden Uygula";
            d["BtnHideToTray"] = "Tepsiye Küçült";
            d["ServiceExeMissing"] = "VictusBatteryService.exe bulunamadı!";
            d["ExpectedLocation"] = "Beklenen konum: {0}";
            d["ServiceInstalling"] = "Servis kuruluyor ve başlatılıyor...";
            d["AdminCancelled"] = "Yönetici izni kullanıcı tarafından iptal edildi.";
            d["ServiceInstallFailed"] = "Servis kurulumu tamamlanamadı.";
            d["ServiceInstallExitCode"] = "Servis kurulumu hata kodu döndürdü ({0}).";
            d["ServiceInstalledWaiting"] = "Servis kuruldu, bağlantı bekleniyor...";

            d["TrayOpen"] = "Kontrol Panelini Aç";
            d["TrayToggleProtection"] = "%{0} Pil Korumasını Aç / Kapat";
            d["TrayTravelModeStart"] = "1 Kez %100 Doldur (Yolculuk Modu)";
            d["TrayTravelModeCancel"] = "Yolculuk Modunu İptal Et (Normal Sınır)";
            d["TrayExit"] = "Çıkış (Servis Arka Planda Çalışmaya Devam Eder)";
            d["TooltipDisconnected"] = "Victus Pil: Servis Bağlı Değil";
            d["TooltipSbis"] = "Victus Pil: {0} | Koruma Aktif (SBIS)";
            d["TooltipSbtc"] = "Victus Pil: {0} | Tutma Modu (SBTC)";
            d["TooltipTravel"] = "Victus Pil: {0} | Yolculuk Modu (%100)";
            d["TooltipLimit"] = "Victus Pil: {0} | Şarj Sınırı %{1}";
            d["TooltipNormal"] = "Victus Pil: {0} | Normal Şarj";
            d["BalloonTitle"] = "HP Victus Pil Koruma";
            d["BalloonServiceNotRunning"] = "Servis çalışmıyor. Kontrol panelinden servisi başlatabilirsiniz.";
            d["BalloonConfigFailed"] = "Ayar güncellenemedi.";
            d["BalloonTravelFailed"] = "Yolculuk modu değiştirilemedi.";
            d["BalloonIpcFailed"] = "Servis ile iletişim kurulamadı.";
            return d;
        }

        private static Dictionary<string, string> BuildDe()
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.Ordinal);
            d["AppTitle"] = "HP Victus Akku-Kontrollzentrum";
            d["AppSubtitle"] = "Hardware-ACPI/WMI-Ladelimitsteuerung";
            d["AlreadyRunningMsg"] = "Das HP Victus Akku-Kontrollzentrum läuft bereits im Infobereich.\nKlicken Sie unten rechts auf das Akkusymbol, um das Fenster zu öffnen.";
            d["ThemeToLight"] = "Helles Design";
            d["ThemeToDark"] = "Dunkles Design";
            d["ThemeTooltip"] = "Zwischen hellem und dunklem Design wechseln.";
            d["LangTooltip"] = "Sprache der Oberfläche wählen.";
            d["PaletteTooltip"] = "Farbpalette auswählen.";
            d["PctFormat"] = "{0}%";

            d["BadgeConnecting"] = "VERBINDE...";
            d["BadgeDisconnected"] = "DIENST GETRENNT";
            d["BadgeSbis"] = "SCHUTZ AKTIV • SBIS";
            d["BadgeSbtc"] = "HALTEMODUS • SBTC";
            d["BadgeTravel"] = "REISEMODUS (100%)";
            d["BadgeNormal"] = "NORMALES LADEN";

            d["Card1Header"] = "LIVE AKKU- & STROMSTATUS";
            d["PowerWaiting"] = "Warte auf Status...";
            d["StatusChecking"] = "Dienststatus wird geprüft...";
            d["PowerOffline"] = "Dienst offline";
            d["StatusOffline"] = "Hintergrunddienst läuft nicht. Sie können ihn unten installieren & starten.";
            d["PowerNoBattery"] = "Akku nicht erkannt";
            d["StatusNoBattery"] = "Netzteil verbunden, Akkuzelle nicht erkannt.";
            d["PowerAcConnected"] = "Netzteil verbunden";
            d["PowerOnBattery"] = "Akkubetrieb";
            d["StatusSbis"] = "Laden gestoppt • Volle Netzteil-Direktleistung ({0:F1} W)";
            d["StatusSbtc"] = "Haltemodus (SBTC) • Laden pausiert ({0:F1} W)";
            d["StatusCharging"] = "Lädt (+{0:F1} W)";
            d["StatusDischarging"] = "Entlädt (-{0:F1} W)";
            d["StatusAcIdle"] = "Netzteil verbunden • Laden im Leerlauf (0.0 W)";
            d["CellVoltage"] = "SPANNUNG";
            d["CellCapacity"] = "KAPAZITÄT";
            d["CellFirmware"] = "FIRMWARE-MODUS";
            d["CellHealth"] = "ZYKLEN / ZUSTAND";
            d["FwUnsupported"] = "Nicht unterstützt / Unlesbar";
            d["FwSbis"] = "SBIS (4) - Laden gestoppt";
            d["FwSbtc"] = "SBTC (3) - Haltemodus";
            d["FwAuto"] = "Normal (0) - Auto";
            d["HealthFormat"] = "{0:F0}% Zustand";
            d["CyclesHealthFormat"] = "{0} Zyklen • {1}";

            d["BannerAboveThreshold"] = "Der Akku liegt über dem {0}%-Limit; der Ladestrom ist auf 0.0 W gestoppt und das Gerät läuft direkt über das Netzteil. Nach Entladung unter {0}% wird das Limit beim nächsten Laden strikt eingehalten.";

            d["Card2Header"] = "LADELIMIT-EINSTELLUNGEN";
            d["ChkEnabled"] = "Akku-Ladelimit aktivieren (Empfohlen)";
            d["ChkEnabledTooltip"] = "Wenn aktiviert, wird das Laden am oberen Limit auf Hardware-Ebene gestoppt.";
            d["PresetLabel"] = "Schnellprofile";
            d["Preset70"] = "70% Max. Schutz";
            d["Preset70Tooltip"] = "Maximale Akkulebensdauer bei dauerhaftem Netzbetrieb (Stopp: 70%, Start: 65%).";
            d["Preset80"] = "80% Empfohlen";
            d["Preset80Tooltip"] = "Ideale Balance zwischen Lebensdauer und Mobilität (Stopp: 80%, Start: 75%).";
            d["Preset90"] = "90% Erweitert";
            d["Preset90Tooltip"] = "Für Tage mit längerer Akkulaufzeit unterwegs (Stopp: 90%, Start: 85%).";
            d["StopThresholdLabel"] = "Laden stoppen bei (%)";
            d["StopThresholdTooltip"] = "Das Laden stoppt auf Hardware-Ebene bei diesem Wert. 80% werden empfohlen.";
            d["StartThresholdLabel"] = "Laden fortsetzen unter (%)";
            d["StartThresholdTooltip"] = "Laden startet wieder unter diesem Wert (mind. 2% unter Stopp-Limit).";
            d["OffModeLabel"] = "Ausgeschaltet (Off-Mode)";
            d["OffModeItemInhibit"] = "Laden sperren (SBIS - Empfohlen)";
            d["OffModeItemHold"] = "Haltemodus (SBTC)";
            d["OffModeItemAuto"] = "Normal (Auto)";
            d["OffModeTooltip"] = "Verhalten im ausgeschalteten Zustand oder Standby:\n• SBIS (Empfohlen): Sperrt das Laden komplett und erhält das Limit auch ausgeschaltet.\n• SBTC: Hält das Laden im Haltemodus.\n• Auto: Werkseinstellung.";
            d["OffModeHint"] = "Tipp: SBIS belassen — volle Netzleistung im Betrieb, Limit bleibt auch ausgeschaltet aktiv.";
            d["BtnSave"] = "Speichern & Anwenden";
            d["BtnTravel"] = "Einmal auf 100% laden (Reisemodus)";
            d["BtnTravelCancel"] = "Reisemodus abbrechen";
            d["BtnTravelTooltip"] = "Lädt einmalig auf 100%. Kehrt nach Abstecken oder Abschluss zum normalen Limit zurück.";

            d["FeedbackPresetSelected"] = "Profil gewählt — zum Anwenden auf Speichern klicken.";
            d["FeedbackUnsaved"] = "Ungespeicherte Änderungen vorhanden.";
            d["FeedbackThresholdError"] = "Stopp-Limit muss mindestens 2% über dem Start-Limit liegen.";
            d["FeedbackApplying"] = "Einstellungen werden angewendet...";
            d["FeedbackSaved"] = "Einstellungen gespeichert und angewendet.";
            d["FeedbackSendError"] = "Einstellungen konnten nicht gesendet werden.";
            d["FeedbackTravelEnabling"] = "Reisemodus wird aktiviert...";
            d["FeedbackTravelCanceling"] = "Reisemodus wird abgebrochen...";
            d["FeedbackTravelEnabled"] = "Reisemodus aktiv: Akku lädt in diesem Zyklus auf 100%.";
            d["FeedbackTravelDisabled"] = "Reisemodus deaktiviert: Normales Ladelimit ist aktiv.";
            d["FeedbackOpFailed"] = "Vorgang fehlgeschlagen.";
            d["FeedbackReapplying"] = "Richtlinie wird erneut angewendet...";
            d["FeedbackReapplied"] = "Aktuelle Richtlinie erneut angewendet.";
            d["FeedbackCmdFailed"] = "Befehl konnte nicht ausgeführt werden.";

            d["Card3Header"] = "DIENSTSTATUS & SCHNELLAKTIONEN";
            d["ServiceDisconnected"] = "Dienststatus: Getrennt / Nicht installiert";
            d["ServiceNotResponding"] = "Hintergrunddienst antwortet nicht.";
            d["ServiceActive"] = "Dienststatus: Aktiv und läuft (SYSTEM)";
            d["ServiceMonitoringActive"] = "Überwachung aktiv.";
            d["LastCheckFormat"] = "Letzte Prüfung: {0}";
            d["BtnInstallService"] = "Dienst installieren & starten (Admin)";
            d["BtnApplyNow"] = "Richtlinie jetzt anwenden";
            d["BtnHideToTray"] = "In Tray minimieren";
            d["ServiceExeMissing"] = "VictusBatteryService.exe nicht gefunden!";
            d["ExpectedLocation"] = "Erwarteter Pfad: {0}";
            d["ServiceInstalling"] = "Dienst wird installiert und gestartet...";
            d["AdminCancelled"] = "Administratorabfrage vom Benutzer abgebrochen.";
            d["ServiceInstallFailed"] = "Dienstinstallation konnte nicht abgeschlossen werden.";
            d["ServiceInstallExitCode"] = "Dienst-Installer lieferte Fehlercode ({0}).";
            d["ServiceInstalledWaiting"] = "Dienst installiert, warte auf Verbindung...";

            d["TrayOpen"] = "Kontrollzentrum öffnen";
            d["TrayToggleProtection"] = "{0}%-Akku-Limit aktivieren / deaktivieren";
            d["TrayTravelModeStart"] = "Einmal auf 100% laden (Reisemodus)";
            d["TrayTravelModeCancel"] = "Reisemodus abbrechen (Normales Limit)";
            d["TrayExit"] = "Beenden (Dienst läuft weiter)";
            d["TooltipDisconnected"] = "Victus Akku: Dienst getrennt";
            d["TooltipSbis"] = "Victus Akku: {0} | Schutz aktiv (SBIS)";
            d["TooltipSbtc"] = "Victus Akku: {0} | Haltemodus (SBTC)";
            d["TooltipTravel"] = "Victus Akku: {0} | Reisemodus (100%)";
            d["TooltipLimit"] = "Victus Akku: {0} | Limit {1}%";
            d["TooltipNormal"] = "Victus Akku: {0} | Normales Laden";
            d["BalloonTitle"] = "HP Victus Akku-Kontrolle";
            d["BalloonServiceNotRunning"] = "Dienst läuft nicht. Starten Sie ihn im Kontrollzentrum.";
            d["BalloonConfigFailed"] = "Einstellungen konnten nicht aktualisiert werden.";
            d["BalloonTravelFailed"] = "Reisemodus konnte nicht umgeschaltet werden.";
            d["BalloonIpcFailed"] = "Keine Verbindung zum Dienst.";
            return d;
        }

        private static Dictionary<string, string> BuildEs()
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.Ordinal);
            d["AppTitle"] = "Centro de Batería HP Victus";
            d["AppSubtitle"] = "Limitador de carga ACPI/WMI por hardware";
            d["AlreadyRunningMsg"] = "El Centro de Batería HP Victus ya se ejecuta en la bandeja del sistema.\nHaz clic en el icono de batería abajo a la derecha para abrirlo.";
            d["ThemeToLight"] = "Tema Claro";
            d["ThemeToDark"] = "Tema Oscuro";
            d["ThemeTooltip"] = "Cambiar entre tema claro y oscuro.";
            d["LangTooltip"] = "Seleccionar idioma de la interfaz.";
            d["PaletteTooltip"] = "Seleccionar paleta de colores.";
            d["PctFormat"] = "{0}%";

            d["BadgeConnecting"] = "CONECTANDO...";
            d["BadgeDisconnected"] = "SERVICIO DESCONECTADO";
            d["BadgeSbis"] = "PROTECCIÓN ACTIVA • SBIS";
            d["BadgeSbtc"] = "MODO ESPERA • SBTC";
            d["BadgeTravel"] = "MODO VIAJE (100%)";
            d["BadgeNormal"] = "CARGA NORMAL";

            d["Card1Header"] = "ESTADO DE BATERÍA Y ENERGÍA";
            d["PowerWaiting"] = "Esperando estado...";
            d["StatusChecking"] = "Comprobando estado del servicio...";
            d["PowerOffline"] = "Servicio sin conexión";
            d["StatusOffline"] = "El servicio en segundo plano no está activo. Instálalo e inícialo abajo.";
            d["PowerNoBattery"] = "Batería no detectada";
            d["StatusNoBattery"] = "Adaptador CA conectado, celda de batería no detectada.";
            d["PowerAcConnected"] = "Adaptador CA conectado";
            d["PowerOnBattery"] = "Usando batería";
            d["StatusSbis"] = "Carga inhibida • Rendimiento directo de CA completo ({0:F1} W)";
            d["StatusSbtc"] = "Modo espera (SBTC) • Carga en pausa ({0:F1} W)";
            d["StatusCharging"] = "Cargando (+{0:F1} W)";
            d["StatusDischarging"] = "Descargando (-{0:F1} W)";
            d["StatusAcIdle"] = "Adaptador CA conectado • Carga en reposo (0.0 W)";
            d["CellVoltage"] = "VOLTAJE";
            d["CellCapacity"] = "CAPACIDAD";
            d["CellFirmware"] = "MODO FIRMWARE";
            d["CellHealth"] = "CICLOS / SALUD";
            d["FwUnsupported"] = "No compatible / Ilegible";
            d["FwSbis"] = "SBIS (4) - Carga inhibida";
            d["FwSbtc"] = "SBTC (3) - Modo espera";
            d["FwAuto"] = "Normal (0) - Auto";
            d["HealthFormat"] = "{0:F0}% Salud";
            d["CyclesHealthFormat"] = "{0} Ciclos • {1}";

            d["BannerAboveThreshold"] = "La batería supera el límite del {0}%, por lo que la carga se cortó a 0.0 W y el equipo funciona directo con CA. Al desconectar y bajar del {0}%, no volverá a superar ese límite.";

            d["Card2Header"] = "AJUSTES DE LÍMITE DE CARGA";
            d["ChkEnabled"] = "Activar límite de carga de batería (Recomendado)";
            d["ChkEnabledTooltip"] = "Cuando está activo, la carga se detiene por hardware al alcanzar tu límite superior.";
            d["PresetLabel"] = "Perfiles rápidos";
            d["Preset70"] = "70% Vida máx.";
            d["Preset70Tooltip"] = "Vida útil máxima para uso continuo enchufado (Parar: 70%, Reanudar: 65%).";
            d["Preset80"] = "80% Recomendado";
            d["Preset80Tooltip"] = "Equilibrio ideal entre vida de batería y portabilidad (Parar: 80%, Reanudar: 75%).";
            d["Preset90"] = "90% Extendido";
            d["Preset90Tooltip"] = "Para días con mayor necesidad de autonomía (Parar: 90%, Reanudar: 85%).";
            d["StopThresholdLabel"] = "Detener carga al (%)";
            d["StopThresholdTooltip"] = "La carga se detiene por hardware al llegar a este porcentaje. Se recomienda 80%.";
            d["StartThresholdLabel"] = "Reanudar carga bajo (%)";
            d["StartThresholdTooltip"] = "La carga se reanuda bajo este valor (mínimo 2% debajo del límite superior).";
            d["OffModeLabel"] = "Con equipo apagado (Off-Mode)";
            d["OffModeItemInhibit"] = "Bloquear carga (SBIS - Recomendado)";
            d["OffModeItemHold"] = "Modo espera (SBTC)";
            d["OffModeItemAuto"] = "Normal (Auto)";
            d["OffModeTooltip"] = "Comportamiento con el equipo apagado o suspendido:\n• SBIS (Recomendado): Inhibe la carga por completo y conserva el límite incluso apagado.\n• SBTC: Mantiene el modo espera.\n• Auto: Comportamiento de fábrica.";
            d["OffModeHint"] = "Consejo: Mantén SBIS — rendimiento CA total al enchufar y protege el límite apagado.";
            d["BtnSave"] = "Guardar y aplicar";
            d["BtnTravel"] = "Cargar al 100% una vez (Modo Viaje)";
            d["BtnTravelCancel"] = "Cancelar Modo Viaje";
            d["BtnTravelTooltip"] = "Carga al 100% para un viaje puntual. Vuelve al límite normal al desenchufar o finalizar.";

            d["FeedbackPresetSelected"] = "Perfil elegido — pulsa Guardar y aplicar.";
            d["FeedbackUnsaved"] = "Hay cambios sin guardar.";
            d["FeedbackThresholdError"] = "El límite de parada debe ser al menos 2% mayor que el de reanudación.";
            d["FeedbackApplying"] = "Aplicando ajustes...";
            d["FeedbackSaved"] = "Ajustes guardados y aplicados al hardware.";
            d["FeedbackSendError"] = "No se pudieron enviar los ajustes al servicio.";
            d["FeedbackTravelEnabling"] = "Activando Modo Viaje...";
            d["FeedbackTravelCanceling"] = "Cancelando Modo Viaje...";
            d["FeedbackTravelEnabled"] = "Modo Viaje activo: cargará al 100% en este ciclo.";
            d["FeedbackTravelDisabled"] = "Modo Viaje desactivado: límite normal activo.";
            d["FeedbackOpFailed"] = "Operación fallida.";
            d["FeedbackReapplying"] = "Reaplicando política de hardware...";
            d["FeedbackReapplied"] = "Política actual reaplicada al hardware.";
            d["FeedbackCmdFailed"] = "No se pudo ejecutar el comando.";

            d["Card3Header"] = "ESTADO DEL SERVICIO Y ACCESOS";
            d["ServiceDisconnected"] = "Estado del servicio: Desconectado / No instalado";
            d["ServiceNotResponding"] = "El servicio en segundo plano no responde.";
            d["ServiceActive"] = "Estado del servicio: Activo y en ejecución (SYSTEM)";
            d["ServiceMonitoringActive"] = "Monitoreo activo.";
            d["LastCheckFormat"] = "Última revisión: {0}";
            d["BtnInstallService"] = "Instalar e iniciar servicio (Admin)";
            d["BtnApplyNow"] = "Aplicar política ahora";
            d["BtnHideToTray"] = "Ocultar en bandeja";
            d["ServiceExeMissing"] = "¡No se encontró VictusBatteryService.exe!";
            d["ExpectedLocation"] = "Ubicación esperada: {0}";
            d["ServiceInstalling"] = "Instalando e iniciando el servicio...";
            d["AdminCancelled"] = "Permiso de administrador cancelado por el usuario.";
            d["ServiceInstallFailed"] = "No se pudo completar la instalación del servicio.";
            d["ServiceInstallExitCode"] = "El instalador devolvió código de error ({0}).";
            d["ServiceInstalledWaiting"] = "Servicio instalado, esperando conexión...";

            d["TrayOpen"] = "Abrir panel de control";
            d["TrayToggleProtection"] = "Activar / Desactivar límite del {0}%";
            d["TrayTravelModeStart"] = "Cargar al 100% una vez (Modo Viaje)";
            d["TrayTravelModeCancel"] = "Cancelar Modo Viaje (Límite normal)";
            d["TrayExit"] = "Salir (El servicio sigue activo)";
            d["TooltipDisconnected"] = "Batería Victus: Servicio desconectado";
            d["TooltipSbis"] = "Batería Victus: {0} | Protección activa (SBIS)";
            d["TooltipSbtc"] = "Batería Victus: {0} | Modo espera (SBTC)";
            d["TooltipTravel"] = "Batería Victus: {0} | Modo Viaje (100%)";
            d["TooltipLimit"] = "Batería Victus: {0} | Límite {1}%";
            d["TooltipNormal"] = "Batería Victus: {0} | Carga normal";
            d["BalloonTitle"] = "Control de Batería HP Victus";
            d["BalloonServiceNotRunning"] = "El servicio no está activo. Puedes iniciarlo desde el panel.";
            d["BalloonConfigFailed"] = "No se pudieron actualizar los ajustes.";
            d["BalloonTravelFailed"] = "No se pudo cambiar el Modo Viaje.";
            d["BalloonIpcFailed"] = "No se pudo comunicar con el servicio.";
            return d;
        }

        private static Dictionary<string, string> BuildFr()
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.Ordinal);
            d["AppTitle"] = "Centre Batterie HP Victus";
            d["AppSubtitle"] = "Limiteur de charge matériel ACPI/WMI";
            d["AlreadyRunningMsg"] = "Le Centre Batterie HP Victus est déjà actif dans la zone de notification.\nCliquez sur l'icône de batterie en bas à droite pour ouvrir la fenêtre.";
            d["ThemeToLight"] = "Thème Clair";
            d["ThemeToDark"] = "Thème Sombre";
            d["ThemeTooltip"] = "Basculer entre le thème clair et le thème sombre.";
            d["LangTooltip"] = "Choisir la langue de l'interface.";
            d["PaletteTooltip"] = "Choisir la palette de couleurs.";
            d["PctFormat"] = "{0}%";

            d["BadgeConnecting"] = "CONNEXION...";
            d["BadgeDisconnected"] = "SERVICE DÉCONNECTÉ";
            d["BadgeSbis"] = "PROTECTION ACTIVE • SBIS";
            d["BadgeSbtc"] = "MODE MAINTIEN • SBTC";
            d["BadgeTravel"] = "MODE VOYAGE (100%)";
            d["BadgeNormal"] = "CHARGE NORMALE";

            d["Card1Header"] = "ÉTAT BATTERIE ET ALIMENTATION";
            d["PowerWaiting"] = "En attente du statut...";
            d["StatusChecking"] = "Vérification de l'état du service...";
            d["PowerOffline"] = "Service hors ligne";
            d["StatusOffline"] = "Le service d'arrière-plan est arrêté. Installez-le et démarrez-le ci-dessous.";
            d["PowerNoBattery"] = "Batterie non détectée";
            d["StatusNoBattery"] = "Adaptateur secteur connecté, batterie non détectée.";
            d["PowerAcConnected"] = "Adaptateur secteur connecté";
            d["PowerOnBattery"] = "Sur batterie";
            d["StatusSbis"] = "Charge inhibée • Alimentation secteur directe ({0:F1} W)";
            d["StatusSbtc"] = "Mode maintien (SBTC) • Charge en pause ({0:F1} W)";
            d["StatusCharging"] = "En charge (+{0:F1} W)";
            d["StatusDischarging"] = "Décharge (-{0:F1} W)";
            d["StatusAcIdle"] = "Adaptateur secteur connecté • Charge inactive (0.0 W)";
            d["CellVoltage"] = "TENSION";
            d["CellCapacity"] = "CAPACITÉ";
            d["CellFirmware"] = "MODE FIRMWARE";
            d["CellHealth"] = "CYCLES / SANTÉ";
            d["FwUnsupported"] = "Non pris en charge / Illisible";
            d["FwSbis"] = "SBIS (4) - Charge inhibée";
            d["FwSbtc"] = "SBTC (3) - Mode maintien";
            d["FwAuto"] = "Normal (0) - Auto";
            d["HealthFormat"] = "{0:F0}% Santé";
            d["CyclesHealthFormat"] = "{0} Cycles • {1}";

            d["BannerAboveThreshold"] = "La batterie dépasse le seuil de {0}% : le courant de charge est coupé à 0.0 W et le PC tourne directement sur secteur. Une fois déchargée sous {0}%, la limite sera respectée au prochain cycle.";

            d["Card2Header"] = "PARAMÈTRES DE LIMITE DE CHARGE";
            d["ChkEnabled"] = "Activer la limite de charge batterie (Recommandé)";
            d["ChkEnabledTooltip"] = "Lorsque activé, la charge est stoppée au niveau matériel à votre seuil supérieur.";
            d["PresetLabel"] = "Profils rapides";
            d["Preset70"] = "70% Durée max.";
            d["Preset70Tooltip"] = "Durée de vie maximale sur secteur en continu (Arrêt : 70%, Reprise : 65%).";
            d["Preset80"] = "80% Recommandé";
            d["Preset80Tooltip"] = "Équilibre idéal entre longévité et mobilité (Arrêt : 80%, Reprise : 75%).";
            d["Preset90"] = "90% Étendu";
            d["Preset90Tooltip"] = "Pour les journées nécessitant plus d'autonomie (Arrêt : 90%, Reprise : 85%).";
            d["StopThresholdLabel"] = "Arrêter la charge à (%)";
            d["StopThresholdTooltip"] = "La charge s'arrête au niveau matériel à ce pourcentage. 80% recommandé.";
            d["StartThresholdLabel"] = "Reprendre la charge sous (%)";
            d["StartThresholdTooltip"] = "La charge reprend sous cette valeur (au moins 2% sous le seuil d'arrêt).";
            d["OffModeLabel"] = "PC éteint (Off-Mode)";
            d["OffModeItemInhibit"] = "Bloquer la charge (SBIS - Recommandé)";
            d["OffModeItemHold"] = "Mode maintien (SBTC)";
            d["OffModeItemAuto"] = "Normal (Auto)";
            d["OffModeTooltip"] = "Comportement PC éteint ou en veille :\n• SBIS (Recommandé) : Bloque totalement la charge et garde la limite même éteint.\n• SBTC : Maintient la charge en pause.\n• Auto : Comportement d'origine.";
            d["OffModeHint"] = "Conseil : Gardez SBIS — pleine puissance secteur et limite préservée PC éteint.";
            d["BtnSave"] = "Enregistrer et appliquer";
            d["BtnTravel"] = "Charger à 100% une fois (Voyage)";
            d["BtnTravelCancel"] = "Annuler le mode Voyage";
            d["BtnTravelTooltip"] = "Charge à 100% pour un trajet. Revient au seuil normal après débranchement ou fin de cycle.";

            d["FeedbackPresetSelected"] = "Profil sélectionné — cliquez sur Enregistrer.";
            d["FeedbackUnsaved"] = "Modifications non enregistrées.";
            d["FeedbackThresholdError"] = "Le seuil d'arrêt doit dépasser le seuil de reprise d'au moins 2%.";
            d["FeedbackApplying"] = "Application des paramètres...";
            d["FeedbackSaved"] = "Paramètres enregistrés et appliqués au matériel.";
            d["FeedbackSendError"] = "Impossible d'envoyer les paramètres au service.";
            d["FeedbackTravelEnabling"] = "Activation du mode Voyage...";
            d["FeedbackTravelCanceling"] = "Annulation du mode Voyage...";
            d["FeedbackTravelEnabled"] = "Mode Voyage actif : charge jusqu'à 100% pour ce cycle.";
            d["FeedbackTravelDisabled"] = "Mode Voyage désactivé : limite normale active.";
            d["FeedbackOpFailed"] = "Échec de l'opération.";
            d["FeedbackReapplying"] = "Réapplication de la règle matérielle...";
            d["FeedbackReapplied"] = "Règle actuelle réappliquée au matériel.";
            d["FeedbackCmdFailed"] = "Impossible d'exécuter la commande.";

            d["Card3Header"] = "ÉTAT DU SERVICE ET RACCOURCIS";
            d["ServiceDisconnected"] = "État du service : Déconnecté / Non installé";
            d["ServiceNotResponding"] = "Le service d'arrière-plan ne répond pas.";
            d["ServiceActive"] = "État du service : Actif et en cours (SYSTEM)";
            d["ServiceMonitoringActive"] = "Surveillance active.";
            d["LastCheckFormat"] = "Dernier contrôle : {0}";
            d["BtnInstallService"] = "Installer et démarrer (Admin)";
            d["BtnApplyNow"] = "Appliquer la règle";
            d["BtnHideToTray"] = "Réduire dans la barre";
            d["ServiceExeMissing"] = "VictusBatteryService.exe introuvable !";
            d["ExpectedLocation"] = "Emplacement attendu : {0}";
            d["ServiceInstalling"] = "Installation et démarrage du service...";
            d["AdminCancelled"] = "Élévation administrateur annulée par l'utilisateur.";
            d["ServiceInstallFailed"] = "L'installation du service a échoué.";
            d["ServiceInstallExitCode"] = "L'installateur a renvoyé le code ({0}).";
            d["ServiceInstalledWaiting"] = "Service installé, en attente de connexion...";

            d["TrayOpen"] = "Ouvrir le panneau";
            d["TrayToggleProtection"] = "Activer / Désactiver la limite de {0}%";
            d["TrayTravelModeStart"] = "Charger à 100% une fois (Voyage)";
            d["TrayTravelModeCancel"] = "Annuler mode Voyage (Limite normale)";
            d["TrayExit"] = "Quitter (Le service reste actif)";
            d["TooltipDisconnected"] = "Batterie Victus : Service déconnecté";
            d["TooltipSbis"] = "Batterie Victus : {0} | Protection (SBIS)";
            d["TooltipSbtc"] = "Batterie Victus : {0} | Maintien (SBTC)";
            d["TooltipTravel"] = "Batterie Victus : {0} | Mode Voyage (100%)";
            d["TooltipLimit"] = "Batterie Victus : {0} | Limite {1}%";
            d["TooltipNormal"] = "Batterie Victus : {0} | Charge normale";
            d["BalloonTitle"] = "Contrôle Batterie HP Victus";
            d["BalloonServiceNotRunning"] = "Le service est arrêté. Démarrez-le depuis le panneau.";
            d["BalloonConfigFailed"] = "Impossible de mettre à jour les paramètres.";
            d["BalloonTravelFailed"] = "Impossible de basculer le mode Voyage.";
            d["BalloonIpcFailed"] = "Communication impossible avec le service.";
            return d;
        }

        private static Dictionary<string, string> BuildPt()
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.Ordinal);
            d["AppTitle"] = "Centro de Bateria HP Victus";
            d["AppSubtitle"] = "Limitador de carga ACPI/WMI por hardware";
            d["AlreadyRunningMsg"] = "O Centro de Bateria HP Victus já está em execução na bandeja do sistema.\nClique no ícone da bateria no canto inferior direito para abrir.";
            d["ThemeToLight"] = "Tema Claro";
            d["ThemeToDark"] = "Tema Escuro";
            d["ThemeTooltip"] = "Alternar entre o tema claro e escuro.";
            d["LangTooltip"] = "Selecionar o idioma da interface.";
            d["PaletteTooltip"] = "Selecionar paleta de cores.";
            d["PctFormat"] = "{0}%";

            d["BadgeConnecting"] = "CONECTANDO...";
            d["BadgeDisconnected"] = "SERVIÇO DESCONECTADO";
            d["BadgeSbis"] = "PROTEÇÃO ATIVA • SBIS";
            d["BadgeSbtc"] = "MODO ESPERA • SBTC";
            d["BadgeTravel"] = "MODO VIAGEM (100%)";
            d["BadgeNormal"] = "CARGA NORMAL";

            d["Card1Header"] = "ESTADO DA BATERIA E ENERGIA";
            d["PowerWaiting"] = "Aguardando status...";
            d["StatusChecking"] = "Verificando status do serviço...";
            d["PowerOffline"] = "Serviço offline";
            d["StatusOffline"] = "O serviço em segundo plano não está ativo. Instale e inicie-o abaixo.";
            d["PowerNoBattery"] = "Bateria não detectada";
            d["StatusNoBattery"] = "Adaptador CA conectado, célula da bateria não detectada.";
            d["PowerAcConnected"] = "Adaptador CA conectado";
            d["PowerOnBattery"] = "Na bateria";
            d["StatusSbis"] = "Carga inibida • Desempenho total direto na energia CA ({0:F1} W)";
            d["StatusSbtc"] = "Modo espera (SBTC) • Carga pausada ({0:F1} W)";
            d["StatusCharging"] = "Carregando (+{0:F1} W)";
            d["StatusDischarging"] = "Descarregando (-{0:F1} W)";
            d["StatusAcIdle"] = "Adaptador CA conectado • Carga ociosa (0.0 W)";
            d["CellVoltage"] = "VOLTAGEM";
            d["CellCapacity"] = "CAPACIDADE";
            d["CellFirmware"] = "MODO FIRMWARE";
            d["CellHealth"] = "CICLOS / SAÚDE";
            d["FwUnsupported"] = "Não suportado / Ilegível";
            d["FwSbis"] = "SBIS (4) - Carga inibida";
            d["FwSbtc"] = "SBTC (3) - Modo espera";
            d["FwAuto"] = "Normal (0) - Auto";
            d["HealthFormat"] = "{0:F0}% Saúde";
            d["CyclesHealthFormat"] = "{0} Ciclos • {1}";

            d["BannerAboveThreshold"] = "A bateria está acima do limite de {0}%, então a carga foi cortada para 0.0 W e o notebook opera direto na energia CA. Após descarregar abaixo de {0}%, o limite será respeitado.";

            d["Card2Header"] = "CONFIGURAÇÕES DE LIMITE DE CARGA";
            d["ChkEnabled"] = "Ativar limite de carga da bateria (Recomendado)";
            d["ChkEnabledTooltip"] = "Quando ativado, o carregamento é interrompido no nível de hardware no limite definido.";
            d["PresetLabel"] = "Perfis rápidos";
            d["Preset70"] = "70% Vida máx.";
            d["Preset70Tooltip"] = "Vida útil máxima para uso contínuo na tomada (Parar: 70%, Retomar: 65%).";
            d["Preset80"] = "80% Recomendado";
            d["Preset80Tooltip"] = "Equilíbrio ideal entre vida da bateria e mobilidade (Parar: 80%, Retomar: 75%).";
            d["Preset90"] = "90% Estendido";
            d["Preset90Tooltip"] = "Para dias que exigem maior autonomia na bateria (Parar: 90%, Retomar: 85%).";
            d["StopThresholdLabel"] = "Parar carga em (%)";
            d["StopThresholdTooltip"] = "A carga para no hardware ao atingir este valor. 80% é recomendado para uso diário.";
            d["StartThresholdLabel"] = "Retomar carga abaixo de (%)";
            d["StartThresholdTooltip"] = "A carga retoma abaixo deste valor (ao menos 2% abaixo do limite de parada).";
            d["OffModeLabel"] = "Com PC desligado (Off-Mode)";
            d["OffModeItemInhibit"] = "Bloquear carga (SBIS - Recomendado)";
            d["OffModeItemHold"] = "Modo espera (SBTC)";
            d["OffModeItemAuto"] = "Normal (Auto)";
            d["OffModeTooltip"] = "Proteção com o PC desligado ou suspenso:\n• SBIS (Recomendado): Bloqueia a carga totalmente e preserva o limite mesmo desligado.\n• SBTC: Mantém em modo espera.\n• Auto: Comportamento padrão de fábrica.";
            d["OffModeHint"] = "Dica: Mantenha SBIS — desempenho máximo na tomada e limite preservado desligado.";
            d["BtnSave"] = "Salvar e aplicar";
            d["BtnTravel"] = "Carregar a 100% 1 vez (Modo Viagem)";
            d["BtnTravelCancel"] = "Cancelar Modo Viagem";
            d["BtnTravelTooltip"] = "Carrega a 100% para uma viagem. Retorna ao limite normal ao desconectar ou concluir o ciclo.";

            d["FeedbackPresetSelected"] = "Perfil selecionado — clique em Salvar e aplicar.";
            d["FeedbackUnsaved"] = "Há alterações não salvas.";
            d["FeedbackThresholdError"] = "O limite de parada deve ser pelo menos 2% maior que o de retomada.";
            d["FeedbackApplying"] = "Aplicando configurações...";
            d["FeedbackSaved"] = "Configurações salvas e aplicadas ao hardware.";
            d["FeedbackSendError"] = "Não foi possível enviar as configurações ao serviço.";
            d["FeedbackTravelEnabling"] = "Ativando Modo Viagem...";
            d["FeedbackTravelCanceling"] = "Cancelando Modo Viagem...";
            d["FeedbackTravelEnabled"] = "Modo Viagem ativo: carregará até 100% neste ciclo.";
            d["FeedbackTravelDisabled"] = "Modo Viagem desativado: limite normal ativo.";
            d["FeedbackOpFailed"] = "Falha na operação.";
            d["FeedbackReapplying"] = "Reaplicando política de hardware...";
            d["FeedbackReapplied"] = "Política atual reaplicada ao hardware.";
            d["FeedbackCmdFailed"] = "Não foi possível executar o comando.";

            d["Card3Header"] = "STATUS DO SERVIÇO E ATALHOS";
            d["ServiceDisconnected"] = "Status do serviço: Desconectado / Não instalado";
            d["ServiceNotResponding"] = "O serviço em segundo plano não está respondendo.";
            d["ServiceActive"] = "Status do serviço: Ativo e em execução (SYSTEM)";
            d["ServiceMonitoringActive"] = "Monitoramento ativo.";
            d["LastCheckFormat"] = "Última verificação: {0}";
            d["BtnInstallService"] = "Instalar e iniciar serviço (Admin)";
            d["BtnApplyNow"] = "Aplicar política agora";
            d["BtnHideToTray"] = "Ocultar na bandeja";
            d["ServiceExeMissing"] = "VictusBatteryService.exe não encontrado!";
            d["ExpectedLocation"] = "Local esperado: {0}";
            d["ServiceInstalling"] = "Instalando e iniciando o serviço...";
            d["AdminCancelled"] = "Elevação de administrador cancelada pelo usuário.";
            d["ServiceInstallFailed"] = "Não foi possível concluir a instalação do serviço.";
            d["ServiceInstallExitCode"] = "O instalador retornou código de erro ({0}).";
            d["ServiceInstalledWaiting"] = "Serviço instalado, aguardando conexão...";

            d["TrayOpen"] = "Abrir painel de controle";
            d["TrayToggleProtection"] = "Ativar / Desativar limite de {0}%";
            d["TrayTravelModeStart"] = "Carregar a 100% 1 vez (Modo Viagem)";
            d["TrayTravelModeCancel"] = "Cancelar Modo Viagem (Limite normal)";
            d["TrayExit"] = "Sair (O serviço continua ativo)";
            d["TooltipDisconnected"] = "Bateria Victus: Serviço desconectado";
            d["TooltipSbis"] = "Bateria Victus: {0} | Proteção ativa (SBIS)";
            d["TooltipSbtc"] = "Bateria Victus: {0} | Modo espera (SBTC)";
            d["TooltipTravel"] = "Bateria Victus: {0} | Modo Viagem (100%)";
            d["TooltipLimit"] = "Bateria Victus: {0} | Limite {1}%";
            d["TooltipNormal"] = "Bateria Victus: {0} | Carga normal";
            d["BalloonTitle"] = "Controle de Bateria HP Victus";
            d["BalloonServiceNotRunning"] = "O serviço não está ativo. Inicie-o pelo painel de controle.";
            d["BalloonConfigFailed"] = "Não foi possível atualizar as configurações.";
            d["BalloonTravelFailed"] = "Não foi possível alternar o Modo Viagem.";
            d["BalloonIpcFailed"] = "Não foi possível comunicar com o serviço.";
            return d;
        }
    }
}
