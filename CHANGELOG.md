# Changelog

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
