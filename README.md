# Garage Lens

**Vehicle previews for Scooter Bros in GTA VI** · Windows x64 · Game 1.0.2.1 · Beta 0.5.1

Highlight a car or bike in Scooter Bros to see its portrait beside the phone. The card stays fixed on the HUD as you move the camera.

**Updated for VISE 0.6.2.** If you already installed VISE 0.6.0 or 0.6.2, run the new setup and choose **Update / repair**. You can keep the default `vise.ini`.

[**Download Windows setup**](https://github.com/GreyTheImp/Garage-Lens/releases/download/v0.5.1/Garage-Lens-Setup.exe) · [Full manual ZIP](https://github.com/GreyTheImp/Garage-Lens/releases/download/v0.5.1/Garage-Lens-0.5.1-manual.zip) · [Release notes and checksums](https://github.com/GreyTheImp/Garage-Lens/releases/tag/v0.5.1) · [Changelog](CHANGELOG.md)

![Elegy Venturas BLVD selected in Scooter Bros with the Garage Lens preview on the left](docs/elegy-venturas-in-game.jpg)

*In-game screenshot from an earlier version on VODKA. The performance overlay was removed from the upper-left corner.*

## Install or update

1. Close the game and run **Garage-Lens-Setup.exe** on Windows 10 or 11 x64 with .NET Framework 4.8.
2. Select the folder containing your runner, for example `vodka.exe`. Drag the folder or executable onto the window, or use **Browse**.
3. If VISE is missing, choose **Install VISE** and confirm the download of 0.6.2. To upgrade an existing VISE installation, use the [official VISE installer](https://github.com/letilav0/VISE/releases/tag/v0.6.2) separately.
4. Choose **Install Garage Lens** for a new installation or **Update / repair** to upgrade. Open Scooter Bros in-game and highlight a vehicle.

![Installer with the VISE prerequisites present](docs/installer.png)

**Manual install** · Extract the manual ZIP. Merge its `plugins` and `scripts` folders into the runner directory. Keep your existing `GarageLens.ini` when upgrading. Both the ASI and Luau script must be updated together. The GitHub source archives require compilation.

## How it works

The native reader follows the phone selection through VISE. It uses the model and title ID of each row, including duplicates, without taking screenshots or reading a save. Legacy aliases and scan intervals are ignored.

- **413 Studio portraits** include 193 standard models and 220 named editions. When only the model is known, its standard portrait stays visible. Unknown models without artwork have no preview.
- **Offline gallery** · Open `plugins/GarageLens/Standouts.html` in your installation. The gallery includes 37 motorcycle editions. Availability varies by game build.
- **Controls** · Press **Ctrl + Shift + L** to toggle previews. Set `LeftPercent`, `TopPercent` and `WidthPercent` under `[Preview]` in `plugins/GarageLens/GarageLens.ini` and restart to reposition the card.
- **Artwork** · The portraits are AI-generated from references. They don’t capture personal modifications or take photos of your own vehicle.

![Studio previews of the Elegy Venturas BLVD and Mer-Can Blast](docs/studio.png)

## Compatibility

Tested in single player on **VODKA 0.7.6 with VISE 0.6.2**, game profile **1.0.2.1**, Luau and the VISE overlay. All 23 selections in a 12-vehicle garage produced the expected HUD previews. VISE 0.6.0 passed offline checks with the official SDK and Windows bundle. Setup also accepts existing 0.5.x installations.

The native reader checks the game image and handler signatures. Other builds and mods changing these handlers may be incompatible. Setup recognizes several runner layouts, including LARP and Victory. Folder detection alone cannot verify runtime compatibility.

The 12-row live test covered the Venturas BLVD and two standard Emerus entries. Other special editions were simulated. Of 220 special title IDs, 216 resolved to names in the game’s text database. [Four IDs remain experimental](README.txt). No vehicles are added or unlocked.

<details>
<summary>VISE installation and recovery</summary>

![Setup offering VISE on a clean installation](docs/vise.png)

With your confirmation, setup downloads the [official VISE 0.6.2 Windows bundle](https://github.com/letilav0/VISE/releases/tag/v0.6.2) and verifies its size and SHA-256 digest. It installs the core, XInput proxy, Luau plugin, profiles, metadata, licenses and default configuration. It skips the trainer and examples. VISE can load other plugins in the same folder.

If you already use VISE, check that `plugins/vise-luau.asi` is present. The overlay defaults to on when `enable_overlay` is absent. If you explicitly disabled it, set `enable_overlay = true` under `[vise]` in `vise.ini` and click **Refresh**. Setup leaves existing VISE files, other loaders and partial installations alone.

**Uninstall** removes matching mod files and keeps changed files, settings and VISE. Replaced files are backed up in `GarageLens-Backups`. To revert, close the game and restore the ASI and script from the same earlier version. Check dependencies before removing VISE separately. The files installed by the optional VISE step are listed in [Vise.cs](installer/Vise.cs).

</details>

## Build and test

Use Visual Studio 2022 Build Tools with x64 C++20, the Windows SDK and .NET Framework 4.8. From PowerShell in the repository root, run

```powershell
.\source\build.cmd
.\source\build.cmd test
.\source\GarageLensCheck.exe .
.\installer\build.ps1 -Test
```

The last command builds `build\Garage-Lens-Setup.exe` and tests setup in isolated folders. It downloads the pinned VISE package for integration tests. Omit `-Test` to build offline. [README.txt](README.txt) covers the optional image utility, in-game reference test and credits.

For VISE compatibility checks, extract the Windows bundle and matching developer SDK. Pass the directories containing `vise-bundle.json` and `bin` to `tests\Check-Vise.ps1 -Bundle <bundle> -Sdk <sdk>`. This checks the game profile, native names and host API, then runs the Luau test with the official offline test host.

## Credits

Thanks to [VISE](https://github.com/letilav0/VISE/tree/v0.5.0) for the SDK, [GTA VI Explorer](https://six.mics.dev/vehicles) and [Leonida Hub](https://leonidahub.org/en/gallery/90-annis-venturas-blvd-elegy-gta-plus) for vehicle references, and the contributors to [Save Garage](https://github.com/HelloMoon-1/save-garage) for variant research.

Independent community project. GTA VI and its trademarks belong to their respective owners. No affiliation with Rockstar Games or Take-Two. See the [code license](LICENSE.txt) and [VISE license](source/VISE-LICENSE.txt). Third-party pictures are excluded from the code license.
