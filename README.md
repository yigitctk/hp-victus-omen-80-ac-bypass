# HP Victus Battery Charge Limiter (80% Hardware Protection)

**Language:** **English** | [Türkçe](README.tr.md)

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011%20(64--bit)-0078D6?style=flat-square)](#requirements--compatibility)
[![Driverless](https://img.shields.io/badge/Kernel%20Driver-None%20(Native%20ACPI%2FWMI)-22C55E?style=flat-square)](#how-it-works)
[![Languages](https://img.shields.io/badge/UI%20Languages-EN%20%7C%20TR%20%7C%20DE%20%7C%20ES%20%7C%20FR%20%7C%20PT-00C6FF?style=flat-square)](#features)
[![Themes](https://img.shields.io/badge/Themes-4%20Palettes%20%C3%97%20Dark%2FLight-FF2E54?style=flat-square)](#screenshots)
[![License: MIT](https://img.shields.io/badge/License-MIT-F59E0B?style=flat-square)](LICENSE)

A lightweight, **driverless** Windows service and modern desktop/tray control center that adds a real **hardware-level 80% battery charge limit** to **HP Victus** and compatible **HP OMEN / Pavilion** laptops — **without sacrificing AC gaming performance**.

Many HP Victus models lack an 80% charge threshold option in BIOS or OMEN Gaming Hub, forcing gamers who stay plugged in to leave their battery constantly stressed at 100%. This project uses HP's native ACPI/WMI charge-inhibit switch (`CommandType = 0x2B`, `GBCO`/`SBCO` → `SBIS`) to stop battery charging at **0.0 W** while keeping the system running at **100% full AC power and full GPU TGP**.

---

## Screenshots

<table>
  <tr>
    <th align="center">Dark Theme (English)</th>
    <th align="center">Light Theme (English)</th>
  </tr>
  <tr>
    <td><img src="docs/screenshots/dark-en.png" alt="HP Victus Battery Control Center - Dark Theme" width="420"/></td>
    <td><img src="docs/screenshots/light-en.png" alt="HP Victus Battery Control Center - Light Theme" width="420"/></td>
  </tr>
</table>

<details>
<summary>Explore All 4 Built-In Color Palettes & Turkish UI Screenshots</summary>
<br/>
<table>
  <tr>
    <th align="center">OMEN Crimson & Obsidian</th>
    <th align="center">Victus Cobalt & Electric Cyan</th>
  </tr>
  <tr>
    <td><img src="docs/screenshots/dark-en.png" alt="OMEN Crimson Palette" width="420"/></td>
    <td><img src="docs/screenshots/palette-cobalt.png" alt="Victus Cobalt Palette" width="420"/></td>
  </tr>
  <tr>
    <th align="center">Emerald Carbon</th>
    <th align="center">Hyper Violet & Plasma Cyan</th>
  </tr>
  <tr>
    <td><img src="docs/screenshots/palette-emerald.png" alt="Emerald Carbon Palette" width="420"/></td>
    <td><img src="docs/screenshots/palette-violet.png" alt="Hyper Violet Palette" width="420"/></td>
  </tr>
  <tr>
    <th align="center">Koyu Tema (Türkçe)</th>
    <th align="center">Açık Tema (Türkçe)</th>
  </tr>
  <tr>
    <td><img src="docs/screenshots/dark-tr.png" alt="HP Victus Pil Koruma Merkezi - Koyu Tema" width="420"/></td>
    <td><img src="docs/screenshots/light-tr.png" alt="HP Victus Pil Koruma Merkezi - Açık Tema" width="420"/></td>
  </tr>
</table>
</details>

---

## Features

- **100% Full AC Performance (Zero GPU/CPU Throttling):** Uses firmware `SBIS` (`0x0500`) charge-inhibit mode (`AC Pass-Through`). `AC Online` stays `True` while battery charge/discharge drops to **`0.0 W`**. Verified under load on an **RTX 4070 Laptop GPU** drawing **100–104 W (120 W max limit)** while locked at 80%.
- **Zero Third-Party Kernel Drivers:** Communicates purely through Windows' signed `root\wmi:hpqBIntM` ACPI interface. 100% compatible with **Windows 11 Secure Boot** and **Core Isolation / Memory Integrity (HVCI)**.
- **Smart Hysteresis & Self-Healing:** Stops charging at `80%` and resumes at `75%` (fully customizable + `70% / 80% / 90%` quick presets). Automatically re-applies protection after sleep/wake, reboot, or if another HP utility resets the EC state.
- **Shutdown Protection (`Off-Mode`):** Keeps charging blocked (`SBIS` or `SBTC`) even while the laptop is powered off and plugged in overnight.
- **One-Shot 100% Travel Mode:** Need a full charge before leaving home? Click **"Charge to 100% Once (Travel Mode)"** — it tops up to 100% once and automatically re-engages your 80% limit afterward.
- **Modern Fluent UI + 4 Color Palettes + Dark & Light Themes + 6 Languages:** Custom-drawn rounded controls (Fluent Toggle Switch, `[ − ] 80% [ + ]` stepper, sleek vector dropdowns — zero legacy Win32 controls), instant switching across **4 color palettes** (`OMEN Crimson`, `Victus Cobalt`, `Emerald Carbon`, `Hyper Violet`), **Dark / Light themes** (including native Windows 11 title bar & tray menu), and **6 languages** (`English`, `Türkçe`, `Deutsch`, `Español`, `Français`, `Português`) with zero restart.
- **100% Offline & Safe Uninstall:** Zero telemetry, zero network access, and running `Uninstall.cmd` always restores normal (`Auto`) firmware charging before removing the service.

---

## Step-by-Step Installation & Usage

> **No Visual Studio or external SDK required!** Built-in Windows `.NET Framework 4.8` compiles everything in ~2 seconds.

### Step 1: Download or Clone
Clone this repository (or download and extract the ZIP):
```powershell
git clone https://github.com/yigitctk/hp-victus-omen-80-ac-bypass.git
cd hp-victus-omen-80-ac-bypass
```

### Step 2: Install & Run Automatic Hardware Verification
Double-click **`Install.cmd`** and approve the single Administrator (UAC) prompt.

What `Install.cmd` does automatically:
1. Compiles all binaries from source via `build.ps1` if `dist\` does not exist yet.
2. Runs a live read/write hardware test on your laptop's BIOS WMI (`Inhibit / SBIS = 4`, `Hold / SBTC = 3`, `Auto = 0`) and verifies AC power stays online.
3. Installs the background Windows Service (`VictusPilLimiterSvc`) securely under `C:\Program Files\VictusPilLimiter\` (`Automatic` startup as `SYSTEM`).
4. Registers `VictusBatteryControl.exe --minimized` for system tray auto-start and opens the Control Panel.
5. Writes a detailed hardware diagnostic report to `logs\verify-report.json`.

### Step 3: Manage Settings from the Control Panel or System Tray
- Double-click **`ControlPanel.cmd`** anytime (or click the green battery-percentage icon in your Windows System Tray).
- Choose a quick preset (**`70% Max Life`**, **`80% Recommended`**, **`90% Extended`**) or fine-tune custom **Stop / Resume** percentages, then click **Save & Apply**.
- Switch **Language (`EN / TR / DE / ES / FR / PT`)** or **Dark / Light Theme** right from the top-right header.

> **Tip if your battery is currently above 80% (e.g. 100%):**
> `SBIS` cuts charging to `0.0 W` without force-discharging the battery (force-discharge disconnects AC power and throttles gaming performance, so it is intentionally avoided). Simply unplug your charger once until the battery drops below 80%, then plug back in — it will stay capped at 80% from then on.

### Step 4: Uninstall Anytime
Double-click **`Uninstall.cmd`** and approve UAC. It cleanly stops the service, **restores firmware charging to normal `Auto` (`0x0000`)**, removes the Windows Service, and cleans up the startup registry key.

---

## Understanding the Settings

| Setting | Description | Recommended |
| :--- | :--- | :--- |
| **Stop Charging At (%)** | Firmware switches to `SBIS` (`0.0 W` charge) when battery reaches this level. | `80%` |
| **Resume Charging Below (%)** | Charging re-enables only after battery drops to or below this value (prevents constant micro-charging). | `75%` |
| **Off-Mode: `SBIS`** | Blocks charging completely (`0.0 W`) even while the laptop is shut down. | **Recommended** |
| **Off-Mode: `SBTC` (Hold)** | Fallback firmware hold mode for select boards where `SBIS` does not persist across shutdown. | Fallback only |
| **Off-Mode: `Auto`** | Re-enables normal charging when the PC is shut down (will charge to 100% overnight if plugged in). | Optional |

---

## Command-Line Interface (CLI)

Once installed, `VictusBatteryService.exe` can be queried or configured from any standard (non-admin) terminal via Named Pipe IPC:

```powershell
# Show live battery, wattage, AC status, and firmware GBCO readback
.\dist\VictusBatteryService.exe status

# Update charge thresholds
.\dist\VictusBatteryService.exe set --stop 80 --start 75 --enabled true --off-mode inhibit

# Toggle one-shot 100% Travel Mode
.\dist\VictusBatteryService.exe bypass --enable
.\dist\VictusBatteryService.exe bypass --cancel

# Print BIOS/WMI hardware diagnostics (requires elevated shell)
.\dist\VictusBatteryService.exe diagnose
```

---

## Building & Running Tests

```powershell
# Compile Core DLL, Windows Service, Tray Control Center, and Unit Tests
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1

# Run all 15 automated hysteresis, config, and Named Pipe IPC tests
.\dist\VictusBattery.Tests.exe
```

---

## How It Works (Technical Architecture)

- **ACPI/WMI Protocol:** Invokes `root\wmi:hpqBIntM` method `hpqBIOSInt4` with `Sign = "SECU"`, `Command = 1` (Read / `GBCO`) or `Command = 2` (Write / `SBCO`), `CommandType = 0x2B`, and a 4-byte `hpqBData` payload (`Size = 4`):
  - `Auto`: `[0x00, 0x00, 0x00, 0x00]` → `GBCO` readback `0/1/2`
  - `Hold (SBTC)`: `[0x00, 0x03, 0x00, 0x00]` → `GBCO` readback `3`
  - `Inhibit (SBIS)`: `[0x00, 0x05, 0x00, 0x00]` → `GBCO` readback `4` (`WACL = 0`, `SBIS = 1`)
- **Security Design:**
  - Service executable lives exclusively in admin-protected `C:\Program Files\VictusPilLimiter\`.
  - Named Pipe (`\\.\pipe\VictusPilLimiterPipe`) explicitly **denies `NetworkSid`** (strictly local machine only) and accepts only 4 validated JSON commands (`status`, `set-config`, `bypass`, `apply-now`).
  - Zero external dependencies, zero network sockets, zero telemetry.

---

## Requirements & Compatibility

- **OS:** Windows 10 or Windows 11 (64-bit) with built-in .NET Framework 4.8.
- **Hardware:** HP Victus, HP OMEN, and compatible HP laptops whose ACPI DSDT/SSDT implements `GBCO`/`SBCO` (`CommandType = 0x2B`).
  - Verified hardware: **HP Victus 16-s1xxx (BIOS F.15)** — full `SBIS (4)` / `SBTC (3)` / `Auto (0)` support, full AC GPU TGP verified.
  - Because compatibility is queried dynamically at runtime, running `Install.cmd` safely detects whether your board supports `0x2B` without flashing BIOS or writing raw EC ports.

---

## Safety & Battery Health FAQ

- **Does using this long-term harm the battery?** No — the exact opposite. High voltage (`100%` / `~13.15 V` on a 3S pack) combined with gaming heat is the primary accelerator of Li-Po capacity fade. Holding at `80%` (`~12.61 V`, `0.0 W` flow) dramatically slows chemical aging. *(Tip: once every 2–3 months, use **Travel Mode (100% Once)** and do a normal discharge down to ~20% to keep the battery gauge calibrated.)*
- **Can it damage my motherboard, BIOS, or GPU?** No. It never flashes BIOS, never modifies voltages/fan curves, never writes raw EC I/O ports (`0x62/0x66`), and never uses force-discharge (`WACL = 1`). It only toggles HP's official firmware `SBIS` charge-inhibit switch via Windows' signed `wmiacpi.sys` WMI bridge.
- **What if I uninstall or reinstall Windows?** Always run `Uninstall.cmd` first — it automatically restores `Auto` (`0x0000`) charging before removing the service. Even if an OS is wiped while `SBIS` is active, a standard HP EC hard reset (unplug AC, hold power button 15 seconds) resets the EC immediately.

---

## License

Released under the [MIT License](LICENSE).
