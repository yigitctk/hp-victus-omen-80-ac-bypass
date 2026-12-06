# HP Victus Pil Koruma Merkezi (%80 Donanım Seviyesi Şarj Sınırlayıcı)

**Dil:** [English](README.md) | **Türkçe**

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011%20(64--bit)-0078D6?style=flat-square)](#gereksinimler-ve-uyumluluk)
[![Sürücüsüz](https://img.shields.io/badge/Çekirdek%20Sürücüsü-Yok%20(Yerleşik%20ACPI%2FWMI)-22C55E?style=flat-square)](#nasıl-çalışır-teknik-mimari)
[![Diller](https://img.shields.io/badge/Arayüz%20Dilleri-EN%20%7C%20TR%20%7C%20DE%20%7C%20ES%20%7C%20FR%20%7C%20PT-00C6FF?style=flat-square)](#özellikler)
[![Temalar](https://img.shields.io/badge/Temalar-4%20Renk%20Paleti%20%C3%97%20Koyu%2FAçık-FF2E54?style=flat-square)](#uygulama-görselleri)
[![Lisans: MIT](https://img.shields.io/badge/Lisans-MIT-F59E0B?style=flat-square)](LICENSE)

BIOS veya OMEN Gaming Hub içinde %80 şarj sınırı bulunmayan **HP Victus** ve uyumlu **HP OMEN / Pavilion** dizüstü bilgisayarlar için geliştirilmiş, **harici çekirdek sürücüsü gerektirmeyen (driverless)** hafif Windows servisi ve modern kontrol paneli.

Oyun bilgisayarlarında tam performans için prizde kullanmak gerekir; ancak pilin sürekli `%100`'de yüksek voltajda beklemesi pil ömrünü erkenden yıpratır. Bu araç, HP'nin yerleşik ACPI/WMI şarj kesme anahtarını (`CommandType = 0x2B`, `GBCO`/`SBCO` → `SBIS`) kullanarak pile giden akımı **`0.0 W`** yapar, ancak bilgisayarı **doğrudan prizden tam CPU/GPU performansıyla** çalıştırmaya devam eder.

---

## Uygulama Görselleri

<table>
  <tr>
    <th align="center">Koyu Tema (Türkçe)</th>
    <th align="center">Açık Tema (Türkçe)</th>
  </tr>
  <tr>
    <td><img src="docs/screenshots/dark-tr.png" alt="HP Victus Pil Koruma Merkezi - Koyu Tema" width="420"/></td>
    <td><img src="docs/screenshots/light-tr.png" alt="HP Victus Pil Koruma Merkezi - Açık Tema" width="420"/></td>
  </tr>
</table>

<details>
<summary>Tüm 4 Renk Paleti ve İngilizce Arayüz Görselleri</summary>
<br/>
<table>
  <tr>
    <th align="center">OMEN Crimson & Obsidian</th>
    <th align="center">Victus Cobalt & Electric Cyan</th>
  </tr>
  <tr>
    <td><img src="docs/screenshots/dark-en.png" alt="OMEN Crimson Paleti" width="420"/></td>
    <td><img src="docs/screenshots/palette-cobalt.png" alt="Victus Cobalt Paleti" width="420"/></td>
  </tr>
  <tr>
    <th align="center">Emerald Carbon</th>
    <th align="center">Hyper Violet & Plasma Cyan</th>
  </tr>
  <tr>
    <td><img src="docs/screenshots/palette-emerald.png" alt="Emerald Carbon Paleti" width="420"/></td>
    <td><img src="docs/screenshots/palette-violet.png" alt="Hyper Violet Paleti" width="420"/></td>
  </tr>
  <tr>
    <th align="center">Dark Theme (English)</th>
    <th align="center">Light Theme (English)</th>
  </tr>
  <tr>
    <td><img src="docs/screenshots/dark-en.png" alt="HP Victus Battery Control Center - Dark Theme" width="420"/></td>
    <td><img src="docs/screenshots/light-en.png" alt="HP Victus Battery Control Center - Light Theme" width="420"/></td>
  </tr>
</table>
</details>

---

## Özellikler

- **%100 Tam Adaptör & Oyun Performansı (AC Pass-Through):** Donanım seviyesindeki `SBIS` (`0x0500`) modu AC adaptörünü kesmez (`AC Online = True`), yalnızca pile giden şarj akımını **`0.0 W`** yapar. **RTX 4070 Laptop GPU** üzerinde pil `%80`'de kilitliyken **`100–104 W` (`120 W` maksimum limit)** tam yükte doğrulanmıştır.
- **Sıfır Harici Sürücü (Güvenli):** `WinRing0` gibi riskli çekirdek sürücüleri kullanmaz; Windows'un imzalı `root\wmi:hpqBIntM` arayüzüyle çalışır. **Windows 11 Secure Boot** ve **Çekirdek Yalıtımı (HVCI)** ile %100 uyumludur.
- **Akıllı Histerezis & Otomatik Onarım:** Varsayılan olarak `%80`'de şarjı durdurur, `%75` ve altına inince tekrar `%80`'e kadar doldurur. Uyku/uyanma veya diğer HP servislerinin sıfırlamasına karşı korumayı otomatik olarak yeniden uygular.
- **Bilgisayar Kapalıyken Koruma (`Off-Mode`):** Kapanışta `SBIS` (veya `SBTC`) modunu firmware'e yazarak gece prizde `%100`'e dolmasını engeller.
- **1 Kez %100 Doldur (Yolculuk Modu):** Dışarı çıkacağınız zaman tek tıkla tek seferlik `%100` dolum yapar, sonrasında otomatik olarak `%80` sınırına döner.
- **Modern Fluent Arayüz + 4 Renk Paleti + Koyu/Açık Tema + 6 Dil:** Özel çizim yuvarlatılmış modern kontroller (Toggle Switch, `[ − ] 80% [ + ]` sayaç, vektör oklu menüler), anında değiştirilebilir **4 renk paleti** (`OMEN Crimson`, `Victus Cobalt`, `Emerald Carbon`, `Hyper Violet`), **Koyu / Açık tema** (Windows 11 başlık çubuğu ve sistem tepsisi menüsü dahil) ve **6 dil** (`Türkçe`, `English`, `Deutsch`, `Español`, `Français`, `Português`).
- **%100 Çevrimdışı ve Güvenli Kaldırma:** Hiçbir ağ erişimi veya telemetri yoktur; `Uninstall.cmd` çalıştırıldığında şarj modu mutlaka normal **`Auto`** durumuna geri döndürülür.

---

## Adım Adım Kurulum ve Kullanım

> **Visual Studio veya ek program gerekmez!** Windows içinde yerleşik gelen `.NET Framework 4.8` derleyicisi her şeyi ~2 saniyede derler.

### 1. Adım: Projeyi İndirin
Repoyu klonlayın (veya ZIP olarak indirip klasöre çıkarın):
```powershell
git clone https://github.com/yigitctk/hp-victus-omen-80-ac-bypass.git
cd hp-victus-omen-80-ac-bypass
```

### 2. Adım: Tek Tıkla Kurulum ve Canlı Donanım Doğrulaması
**`Install.cmd`** dosyasına çift tıklayın ve açılan Yönetici (UAC) izninde **"Evet"** deyin.

`Install.cmd` otomatik olarak şunları yapar:
1. `dist\` klasörü yoksa `build.ps1` ile tüm programı sıfırdan derler.
2. Bilgisayarınızın BIOS WMI arayüzünde gerçek donanım testini (`Inhibit / SBIS = 4`, `Hold / SBTC = 3`, `Auto = 0`) çalıştırır ve AC adaptörünün kesilmediğini doğrular.
3. Arka plan Windows Servisini (`VictusPilLimiterSvc`) güvenli `C:\Program Files\VictusPilLimiter\` klasörüne kurar ve otomatik başlatır.
4. Sistem tepsisi uygulamasını Windows başlangıcına ekler ve Kontrol Panelini açar.
5. Donanım test raporunu `logs\verify-report.json` dosyasına kaydeder.

### 3. Adım: Kontrol Paneli ve Sistem Tepsisi
- İstediğiniz zaman **`ControlPanel.cmd`** dosyasından veya sağ alttaki sistem tepsisi pil ikonundan kontrol panelini açabilirsiniz.
- **Hızlı Profil** butonlarından (`%70 Maks. Ömür`, `%80 Önerilen`, `%90 Uzun Kullanım`) birini seçebilir veya özel durdurma/başlatma yüzdesi belirleyip **Ayarları Kaydet ve Uygula** butonuna basabilirsiniz.
- Sağ üstten dil (**`TR / EN / DE / ES / FR / PT`**) ve **Koyu / Açık Tema** seçebilirsiniz.

> **Piliniz kurulum anında %80'in üzerindeyse (ör. %100):**
> `SBIS` modu oyun performansını düşürmemek için pili zorla deşarj etmez; yalnızca şarj akımını `0.0 W`'a keser. Şarj kablosunu bir kez çıkarıp pil `%80` altına indiğinde tekrar taktığınızda bir daha `%80`'i geçmeyecektir.

### 4. Adım: Kaldırma
İstediğiniz zaman **`Uninstall.cmd`** dosyasına çift tıklayarak servisi durdurabilir, firmware şarj modunu normal **`Auto` (`0x0000`)** durumuna döndürebilir ve servisi temizce silebilirsiniz.

---

## Ayarlar Ne İşe Yarar?

| Ayar | Açıklama | Öneri |
| :--- | :--- | :--- |
| **Şarjı Durdurma Sınırı (%)** | Pil bu yüzdeye ulaştığında firmware `SBIS` (`0.0 W`) moduna geçer. | `%80` |
| **Yeniden Başlatma Sınırı (%)** | Pil bu değerin altına inmeden tekrar şarj başlamaz (gereksiz mini döngüleri önler). | `%75` |
| **Off-Mode: `SBIS`** | Bilgisayar kapalıyken de pile akım gitmesini tamamen (`0.0 W`) keser. | **Önerilen** |
| **Off-Mode: `SBTC` (Tutma Modu)** | Kapanışta `SBIS` tutmayan bazı HP modellerinde yedek koruma modudur. | Yalnızca yedek |
| **Off-Mode: `Auto`** | Bilgisayar kapandığında korumayı kapatır (gece prizde `%100` doldurur). | İsteğe bağlı |

---

## Komut Satırı (CLI) Kullanımı

```powershell
# Canlı pil, watt, AC durumu ve firmware GBCO bilgisini göster
.\dist\VictusBatteryService.exe status

# Eşikleri güncelle
.\dist\VictusBatteryService.exe set --stop 80 --start 75 --enabled true --off-mode inhibit

# 1 Kez %100 Yolculuk Modunu aç / iptal et
.\dist\VictusBatteryService.exe bypass --enable
.\dist\VictusBatteryService.exe bypass --cancel

# Donanım WMI tanılaması (Yönetici terminali gerekir)
.\dist\VictusBatteryService.exe diagnose
```

---

## Derleme ve Otomatik Testler

```powershell
# Core DLL, Servis, Kontrol Paneli ve Test paketini derle
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1

# 15 senaryolu histerezis, yapılandırma ve Named Pipe IPC testini çalıştır
.\dist\VictusBattery.Tests.exe
```

---

## Nasıl Çalışır? (Teknik Mimari)

- **ACPI/WMI Protokolü:** `root\wmi:hpqBIntM` üzerindeki `hpqBIOSInt4` metoduna `Sign = "SECU"`, `Command = 1` (Okuma / `GBCO`) veya `Command = 2` (Yazma / `SBCO`), `CommandType = 0x2B` ve 4 byte `hpqBData` (`Size = 4`) gönderir:
  - `Auto`: `[0x00, 0x00, 0x00, 0x00]` → `GBCO` geri okuması `0/1/2`
  - `Hold (SBTC)`: `[0x00, 0x03, 0x00, 0x00]` → `GBCO` geri okuması `3`
  - `Inhibit (SBIS)`: `[0x00, 0x05, 0x00, 0x00]` → `GBCO` geri okuması `4` (`WACL = 0`, `SBIS = 1`)
- **Güvenlik Tasarımı:**
  - `SYSTEM` servisi yalnızca yönetici yazma iznine sahip `C:\Program Files\VictusPilLimiter\` yolundan çalışır.
  - Yerel Named Pipe (`\\.\pipe\VictusPilLimiterPipe`) ağ erişimini (`NetworkSid`) açıkça engeller ve yalnızca 4 doğrulanmış pil kontrol komutunu kabul eder.
  - Sıfır harici bağımlılık, sıfır ağ erişimi, sıfır telemetri.

---

## Gereksinimler ve Uyumluluk

- **İşletim Sistemi:** Windows 10 veya Windows 11 (64-bit, yerleşik .NET Framework 4.8).
- **Donanım:** ACPI DSDT/SSDT tablosunda `GBCO`/`SBCO` (`0x2B`) bulunan HP Victus, OMEN ve uyumlu HP dizüstü bilgisayarlar.
  - Doğrulanan donanım: **HP Victus 16-s1xxx (BIOS F.15)**.

---

## Güvenlik ve Pil Sağlığı (SSS)

- **Uzun vadede pile zararı olur mu?** Hayır, tam tersi pil ömrünü ciddi şekilde uzatır. Lityum-polimer pilleri en hızlı yıpratan şey oyun sıcaklığında sürekli `%100` (`~13.15 V`) yüksek voltajda beklemektir; `%80` (`~12.61 V`, `0.0 W`) seviyesinde dinlenmek yaşlanmayı belirgin biçimde yavaşlatır. *(Öneri: 2–3 ayda bir **1 Kez %100 Doldur** ile normal kullanım döngüsü yapmak pil yüzde ölçümünü taze tutar.)*
- **Bilgisayarı, anakartı veya BIOS'u bozma riski var mı?** Hayır. BIOS flashlamaz, voltaj/fan değiştirmez, ham EC portlarına (`0x62/0x66`) yazmaz ve zorla deşarj (`WACL = 1`) kullanmaz. Yalnızca HP'nin kendi firmware'indeki resmi `SBIS` şarj kesme anahtarını Windows'un imzalı WMI sürücüsü üzerinden açıp kapatır.
- **Kaldırırken veya format atarken ne olur?** `Uninstall.cmd` kaldırmadan önce şarjı mutlaka normal `Auto` (`0x0000`) moduna geri döndürür. Format gibi bir durumda `SBIS` açık kalsa bile şarj kablosunu çıkarıp güç tuşuna 15 saniye basılı tutarak yapılan standart HP EC sıfırlaması anında normale döndürür.

---

## Lisans

Bu proje [MIT Lisansı](LICENSE) ile lisanslanmıştır.
