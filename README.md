# Garage Lens

**Vehicle previews for Scooter Bros in GTA VI** · Windows x64 · Game 1.0.2.1 · 0.5.2 beta

Highlight a car or bike in Scooter Bros to see its portrait beside the phone. The card stays fixed on the HUD as you move the camera.

**New in 0.5.2** · Setup can install or update VISE and find the right folder when you select the LarpSandwich launcher.

[**Download Windows setup**](https://github.com/GreyTheImp/Garage-Lens/releases/download/v0.5.2/Garage-Lens-Setup.exe) · [Full manual ZIP](https://github.com/GreyTheImp/Garage-Lens/releases/download/v0.5.2/Garage-Lens-0.5.2-manual.zip) · [Release notes and checksums](https://github.com/GreyTheImp/Garage-Lens/releases/tag/v0.5.2) · [Changelog](CHANGELOG.md)

![Baller ST-D highlighted in Scooter Bros beside its Garage Lens preview](docs/larpsandwich-baller-st-d.jpg)

*Captured in-game on LarpSandwich 0.1.6-beta with VISE 0.9.0. [See the Elegy Venturas BLVD preview](docs/larpsandwich-elegy-venturas.jpg).*

## Install or update

1. Close the game and run **Garage-Lens-Setup.exe** on Windows 10 or 11 x64 with .NET Framework 4.8.
2. Select a detected runner, drag a folder or executable onto the window, or use **Browse**. For LarpSandwich, select the package folder or `LarpSandwich.exe`. Check that the destination ends in `bin` beside `larp.exe`.
3. Choose **Install VISE** for a new installation or **Check VISE updates** for an existing one. When a newer release is available, review the version and destination, then confirm **Update VISE**. You can keep a working version and install Garage Lens offline.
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

**LarpSandwich 0.1.6-beta with VISE 0.9.0** passed two in-game runs with DLSS Frame Generation set to 3×. Each run verified all 23 selections in a 12-vehicle garage and 21 HUD updates. The two adjacent Emerus entries use the same portrait in both directions.

The current build passed offline SDK and Luau tests on VISE 0.5.2, 0.6.0, 0.6.2, 0.7.0, 0.7.1, 0.8.0 and 0.9.0. Garage Lens 0.5.1 previously passed the in-game test on VODKA 0.7.6 with VISE 0.6.2.

Setup recognizes Windows runners from the VISE installer and [PortRadar](https://portradar.net/), including LARP forks, VODKA, Victory, Sousa, Jaxe and Aura. A renamed executable needs an unambiguous folder with SDL3 and runner shader files. Detection identifies a destination. The native reader still checks the game image and handler signatures for **1.0.2.1**.

The plugin uses public HUD canvas functions when available and falls back to the earlier bridge on older hosts. It requires host ABI 1.5 or newer within ABI major 1, Luau and the HUD. A changed phone protocol or rendering behavior may still require a Garage Lens update.

The 12-row live test covered the Venturas BLVD and two standard Emerus entries. Other special editions were simulated. Of 220 special title IDs, 216 resolved to names in the game’s text database. [Four IDs remain experimental](README.txt). No vehicles are added or unlocked.

<details>
<summary>VISE installation and recovery</summary>

![Setup offering VISE on a clean installation](docs/vise.png)

Setup checks the [latest stable VISE release](https://github.com/letilav0/VISE/releases/latest). After confirmation it verifies the Windows x64 bundle against the size and SHA-256 published by GitHub. It checks the bundle format, profile, and five native names, hashes and addresses. For new releases it also verifies the matching SDK archive and compares the host and HUD declarations with the embedded header. Setup reads the header without executing the SDK.

A clean install adds the core, XInput proxy, Luau, profiles, licenses, metadata and default configuration. Updates download the old release too, verify the files being replaced and refresh existing supported VISE plugins. Setup preserves `vise.ini`, custom mods and disabled plugins. If you disabled the overlay, set `enable_overlay = true` under `[vise]` and click **Refresh**.

If the latest release fails the profile or SDK compatibility checks, setup can offer the offline-tested 0.9.0 bundle with confirmation. It never downgrades VISE. A failed integrity check stops installation. Use the official installer for partial, modified or unrecognized installations. Avoid installing a second host on top of an integrated loader.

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

The last command builds `build\Garage-Lens-Setup.exe` and tests setup in isolated folders. Integration tests download the latest Windows bundle, its SDK and the 0.5.0 bundle for upgrade tests. Omit `-Test` to build offline. [README.txt](README.txt) covers the optional image utility, in-game reference test and credits.

For VISE compatibility checks, extract the Windows bundle and matching developer SDK. Pass the directories containing `vise-bundle.json` and `bin` to `tests\Check-Vise.ps1 -Bundle <bundle> -Sdk <sdk>`. This checks the game profile, native names, host API and HUD API, then runs the Luau test with the official offline test host.

## Credits

Thanks to [VISE](https://github.com/letilav0/VISE/tree/v0.9.0) for the SDK, [GTA VI Explorer](https://six.mics.dev/vehicles) and [Leonida Hub](https://leonidahub.org/en/gallery/90-annis-venturas-blvd-elegy-gta-plus) for vehicle references, and the contributors to [Save Garage](https://github.com/HelloMoon-1/save-garage) for variant research.

Independent community project. GTA VI and its trademarks belong to their respective owners. No affiliation with Rockstar Games or Take-Two. See the [code license](LICENSE.txt) and [VISE license](source/VISE-LICENSE.txt). Third-party pictures are excluded from the code license.
