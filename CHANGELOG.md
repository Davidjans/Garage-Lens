# Changelog

## 0.5.2 beta · 19 December 2026

- Setup checks the latest stable Windows release of VISE and offers installation or an upgrade with confirmation. It verifies release files, preserves settings, backs up replacements and rolls back failed writes.
- Setup checks the game profile, native map and SDK interfaces. If a compatibility check fails, it can offer the offline-tested 0.9.0 release without downgrading VISE.
- Garage Lens uses the public VISE HUD canvas API when available and retains support for the earlier bridge.
- Added Windows runner layouts and fork names. LarpSandwich now targets `bin\larp.exe` when the launcher or package folder is selected.
- Offline installation tests covered upgrades from 13 official releases between 0.2.0 and 0.8.0 to 0.9.0.
- Verified 46 selections across two in-game runs on LarpSandwich 0.1.6-beta with VISE 0.9.0. The live test now accepts the same 12 vehicles in any order and accounts for adjacent rows sharing a portrait.

## 0.5.1 beta · 16 December 2026

### VISE 0.6.2 compatibility

- Fixed setup rejecting VISE 0.6.0 and 0.6.2. Setup now shows the version from the bundle manifest and still accepts 0.5.x for game profile 1.0.2.1.
- The stock VISE configuration works without editing `vise.ini`. Setup still warns when the overlay is explicitly disabled.
- On a clean installation, **Install VISE** offers the official 0.6.2 Windows bundle and verifies its size and SHA-256. Existing VISE files stay in place.
- Garage Lens checks the HUD drawing functions before starting the vehicle reader and logs missing Luau features.
- Added tests for the VISE host API, phone script and installer. The 413 portraits and automatic matching rules are unchanged.

Close the game and choose **Update / repair**. To upgrade VISE itself, use its [official installer](https://github.com/letilav0/VISE/releases/tag/v0.6.2).

## 0.5.0 beta · 14 December 2026

### Automatic previews in Scooter Bros

- Garage Lens now reads the selected row, vehicle model and title ID from the phone through VISE. It no longer captures the screen or requires Windows OCR.
- Named editions that share a model can have different portraits. The regular Elegy and the Elegy Venturas BLVD are a good example. If the phone only identifies the base car, Garage Lens keeps its standard portrait.
- The list refreshes each time you open the app. Duplicate models keep their positions. You don’t need to assign pictures, create aliases or share a save file.
- Added 219 portraits, bringing the total to **413** across 193 standard models and 220 named editions. Open `plugins/GarageLens/Standouts.html` to browse the special editions offline.
- The plugin prepares images on a background thread and caches up to 12 cards. The preview stays fixed on the HUD while you move the camera.

### Updating from 0.4.1

Close the game, run **Garage-Lens-Setup.exe**, select your existing installation and click **Update / repair**. Setup keeps your INI file and backs up replaced files. Old OCR aliases and scan timing settings are ignored. New installations can use **Install VISE** if prompted. The manual ZIP includes the full mod.

### Compatibility and coverage

Tested on Windows x64 with VODKA, game profile **1.0.2.1**, VISE **0.5.0**, Luau and the overlay enabled. Other runners are unverified. The native plugin checks the game image and its handlers before enabling previews.

Two in-game passes through a 12-vehicle garage produced 46 matching HUD submissions, including the Venturas BLVD. The other special editions were tested with simulated rows. The game’s text database confirmed 216 special title IDs. Four remain experimental. Studio portraits are AI-generated and may differ from personal paint, wheels and upgrades.

## 0.4.1 beta · 13 December 2026

Added Windows setup with optional VISE installation, a fixed HUD and 194 Studio portraits. This version used local Windows OCR.
