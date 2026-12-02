# Virtual EFB (Electronic Flight Bag)

An open-source Electronic Flight Bag designed for flight simulator enthusiasts (Microsoft Flight Simulator, X-Plane, Prepar3D).

Virtual EFB runs **100% standalone as a full-screen Android tablet & phone application (`EFB.apk`)** — **no files are required on your computer**! If you also want to use Virtual EFB in a desktop browser or drop `.pdf` checklists into a Windows folder for automatic Wi-Fi syncing, an **optional lightweight PC companion folder (`Virtual-EFB.zip`)** is included as well.

> [!IMPORTANT]
> **Upgrading from v2.3 or Earlier — Please Uninstall Your Current App First, Then Redownload `EFB.apk`**
> - **Android Tablet / Phone (One-Time Reinstall)**: Because `v2.5.x` introduces built-in 1-tap Over-The-Air (OTA) updates and a permanent signing key, **you must UNINSTALL your current EFB app first, then download and install the new [`EFB.apk`](../../releases/latest/download/EFB.apk)**.
>   - *Using PC Sync?* All of your custom apps, SimBrief Pilot ID, and `.pdf` checklists on your PC will sync right back to your tablet automatically as soon as you launch `v2.5.x`!
>   - *Tablet-only (no PC files)?* Before uninstalling the old app, open **⚙ Settings → EXPORT APPS** to save a backup file on your device, then tap **IMPORT APPS** after installing the new `EFB.apk`.
> - **Simulator PC (Optional)**: If you use the PC companion server, download **[`Virtual-EFB.zip`](../../releases/latest/download/Virtual-EFB.zip)** and extract the new **`Virtual-EFB`** folder (no version number in the folder name — version numbers only appear inside the web browser and Android app). When you run `Start-EFB.bat`, it will **automatically import** your saved apps, settings, and `.pdf` checklists from your old `Virtual-EFB-v2.3` folder!
> - **After `v2.5.0+`**: You will **never need to redownload `EFB.apk` or `Virtual-EFB.zip` again** — all future updates appear as a 1-tap green **`↑ UPDATE`** button directly inside the app and web browser!

![Virtual EFB Interface](preview.jpg)

---

## Highlights & Features

### ✈️ Cockpit Design & Avionics Aesthetic
* **Cockpit Theme**: Sleek, high-contrast dark cockpit aesthetic utilizing **B612**—the open-source font designed for aircraft cockpit displays.
* **Customizable Layout**: Live **App Icon Size** slider (`44px`–`108px`), **5 cockpit background presets** (`Cockpit Blue`, `OLED Black`, `Night Radar`, `Carbon Slate`, `Dusk Horizon`), plus **custom background photos** (`+ ADD PHOTO`).
* **Status Bar & Switcher**: Real-time **UTC (Zulu) clock**, **1-tap Running App Switcher** tabs to jump instantly between open apps, battery monitor, night-dimming slider, screen wake-lock toggle, and a responsive **2-row mobile phone layout**.
* **1-Tap Over-The-Air (OTA) Updates**: Checks GitHub Releases directly from your phone/tablet (or PC) and displays a green **`↑ UPDATE`** pill in the top bar with a **What's New** preview and built-in **Changelog** viewer.

### 📋 Built-In SimBrief OFP PDF Viewer & Flight Integration
* **Flight Plan (`OFP`) App**: Pulls and renders your full **SimBrief Operational Flight Plan (OFP) PDF** directly inside the EFB with automatic offline caching, **Night Mode** inverted reading, **Zoom / Fit Width**, and **Mark / Clear** fuel & waypoint highlighting.
* **Callsign & Runway Sync**: Enter your **SimBrief Pilot ID** (or username) in **⚙ Settings** and tap **FETCH** to display your active callsign in the top bar and import departure/arrival runways and Navigraph magnetic headings into **Wind & Conv**.

### 🎧 Built-In vPilot Dashboard, VATSIM Radar & Automatic PC IP Discovery
* **Automatic Simulator PC IP Discovery**: On Android, Virtual EFB automatically scans your local Wi-Fi subnet to find your Simulator PC running a local vPilot web dashboard (`:8085`) or the optional EFB Companion Server (`:8088`) — zero manual IP typing required (or tap **AUTO** in Settings anytime).
* **vPilot & VATSIM Radar Tiles**: Built-in **vPilot** (`http://{SIM_PC}:8085/`) and **VATSIM Radar** tiles work out of the box, and any custom local add-on URL can use `{SIM_PC}` (e.g. `http://{SIM_PC}:8080/`) to track your PC's IP automatically.
  * **Download the companion vPilot Tablet Dashboard add-on**: https://flightsim.to/addon/118837/vpilot-tablet-dashboard

### ☑ Interactive PDF Checklists (On-Device or Optional Wi-Fi Sync)
* **Direct On-Device Import (`+ PDF`)**: Add `.pdf` checklists directly from your Android phone or tablet storage without needing a PC.
* **Interactive Markup & Turnaround Reset**: Tap anywhere on a PDF checklist to place green `✓` checkmarks, drag to highlight procedures, and tap **CLEAR** to reset all marks for your next flight leg.
* **Optional Two-Way PC Wi-Fi Sync**: If you use the PC folder, drop `.pdf` checklists into `checklists/` on Windows (including aircraft subfolders like `checklists/A320/*.pdf`) and `Start-EFB.bat` automatically indexes and caches them onto your tablet (`✓ X/X OFFLINE`).

### 📝 Writable Flight Notes / Scratchpad + Live VATSIM ATC
* **Handwriting & Stylus Support**: Multi-page ink scratchpad with **Pen**, **Highlighter**, **Eraser**, 6 cockpit ink colors, 3 stroke widths, **Undo/Redo**, **Dark Slate / Light Paper** toggle, and **Stylus-only** palm-rejection mode.
* **Aviation Templates & Live ATC Strip**: Switch per page between **CRAFT / ATIS**, **Lined**, **Grid**, and **Blank** sheets, and tap **ATC** to view live online **VATSIM controller frequencies** (`DEL / GND / TWR / APP / CTR`) for your route.

### 🧭 Wind Components, TOD Calculator, METAR & Live D-ATIS
* **Runway Wind Vectors**: Enter any ICAO airport code to calculate headwind, tailwind, and crosswind components and highlight the optimal runway.
* **Top of Descent (TOD) & Crossing V/S Calculator**: Live 3° glidepath Top of Descent distance and required vertical speed (`fpm`) for ATC altitude crossing restrictions.
* **Live VATSIM ATC, METAR & Real-World D-ATIS**: Displays live VATSIM frequencies and Digital ATIS, falling back to real-world Departure/Arrival D-ATIS via the native Android CORS bridge.
* **Conversion Tools**: Instant conversions for Fuel (KG, LBS, US Gal, Litres), Weight, Pressure (hPa ↔ inHg), and Distance/Speed.

---

## Quick Start Guide — Choose Your Setup

### Option A: Android Tablet / Phone Only (No PC Files Required)
> **Upgrading from v2.3 or earlier?** Remember to **uninstall your existing EFB app first**, then install the new `EFB.apk` below.

1. On your Android phone or tablet, download **[`EFB.apk`](../../releases/latest/download/EFB.apk)** directly from GitHub Releases.
2. Open the downloaded **`EFB.apk`** with Android's **Package Installer** and tap **Install** *(tap "Install anyway" if Android Play Protect prompts for an unknown developer)*.
3. Launch **EFB** from your home screen — **you're ready to fly!**
   * Tap **⚙ Settings**, enter your **SimBrief Pilot ID**, and tap **FETCH** to load your active OFP and route.
   * Tap **`+ PDF`** inside **Checklists** to add any aircraft `.pdf` checklists stored on your tablet/phone.
   * Future app updates appear automatically on the top bar via **`↑ UPDATE`** directly from GitHub!

---

### Option B: Add the Optional Windows PC Companion Folder (`Virtual-EFB.zip`)
Use this option if you **also** want to open Virtual EFB in your desktop browser (`http://localhost:8088/`), manage custom tiles/backgrounds from your PC with automatic two-way Wi-Fi sync, or sync a Windows `checklists/` folder to your tablet:

1. Download **[`Virtual-EFB.zip`](../../releases/latest/download/Virtual-EFB.zip)** from the [Latest Release](../../releases/latest).
2. Extract the **`Virtual-EFB`** folder anywhere on your PC (for example, `Documents\Virtual-EFB` or `C:\Virtual-EFB`).
   * *Note: The folder name intentionally has no version number—version numbers are shown inside the web browser and Android app, and future updates happen in-place via the **`↑ UPDATE`** button.*
   * *Upgrading from v2.3?* Simply run `Start-EFB.bat`—your saved apps, SimBrief ID, and `.pdf` checklists from your old `Virtual-EFB-v2.3` folder are imported automatically!
3. Drop any aircraft `.pdf` checklists into the `checklists/` folder.
4. Double-click **`Start-EFB.bat`** (runs via built-in Windows PowerShell — 100% Windows 10/11 Smart App Control safe) to open `http://localhost:8088/` and sync automatically with your Android app over Wi-Fi!
   *(While flying, you can close the PC server window anytime—cached checklists and all tools continue running standalone on your tablet).*

> [!WARNING]
> **Web Browser Limitations vs. Dedicated Android App**
> While the EFB can be opened in any desktop web browser (`http://localhost:8088/`), **not all features work inside a standard desktop browser**:
> 1. **Blocked Iframe Embedding**: Websites such as VATSIM Radar or Navigraph Charts block desktop browser iframes via `X-Frame-Options` / `CSP` headers (they open in a separate browser tab on PC, whereas the Android app embeds them seamlessly inside the EFB).
> 2. **CORS Restrictions**: Real-world Digital ATIS (D-ATIS) and certain flight feeds require the Android app's native `EFBNative` bridge.
> 3. For full cockpit functionality, the standalone Android app (**`EFB.apk`**) is strongly recommended.

---

## Adding & Customizing Apps

Tap **+ ADD APP** on the top bar of your tablet, phone, or PC (`http://localhost:8088/`):
* **Web Address**: Enter any flight simulation URL (or use `{SIM_PC}` for local PC tools like `http://{SIM_PC}:8085/`).
* **HTML File**: Select any single-file HTML web utility saved on your device.
* **Custom Icons & Reordering**: Choose cockpit highlight colors, emoji/letter icons, or upload custom images. Tap **EDIT** (or long-press any tile) and drag tiles directly to reorder them.

---

## Building `EFB.apk` from Source

The repository includes a dependency-free PowerShell build script that compiles `EFB.apk` using the Android Command-Line Tools without requiring Android Studio or Gradle:

```powershell
powershell -ExecutionPolicy Bypass -File android\build.ps1
```
*(Requires Windows 10/11, JDK 17+, and Android SDK Platform 34 + Build-Tools 34.0.0).*

---

## Directory Structure

```text
Virtual-EFB/
├── Start-EFB.bat           # Optional 1-click launcher for the PC web UI & Wi-Fi sync server
├── EFB.apk                 # Standalone Android tablet & phone installer
├── index.html              # EFB launcher shell
├── css/                    # Cockpit theme, backgrounds & responsive mobile styling
├── js/                     # EFB app state, Wi-Fi sync, OTA updater & changelog
├── apps/                   # Built-in Flight Plan (OFP), Checklists, Notes, Wind Calc & Windy
├── checklists/             # Drop your aircraft PDF checklists here (when using PC sync)
├── data/                   # Runway heading corrections & local synced state (state.json)
├── vendor/                 # Bundled runway database & PDF.js library
├── android/                # Native Android app source (WebView + OTA + Wi-Fi discovery)
└── tools/                  # Smart App Control-safe PowerShell server & release packaging scripts
```

---

## Disclaimer

Virtual EFB is an independent, community-built open-source project for **flight simulation use only** (never for real-world aviation). It is not affiliated with, endorsed by, or sponsored by Navigraph, SimBrief, VATSIM, vPilot, Windy, Microsoft, Laminar Research, or any aircraft/avionics manufacturer. Any third-party websites or local simulator dashboards opened within Virtual EFB remain the property of their respective owners.

## License

This project is open-source under the [MIT License](LICENSE).
Cockpit font **B612** is licensed under the SIL Open Font License (OFL).
