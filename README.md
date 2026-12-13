# Garage Lens

**Vehicle previews for Scooter Bros in GTA VI** · Windows x64 · Game 1.0.2.1 · Beta 0.4.1

Highlight a car or motorcycle on the phone to see its portrait on the left of the HUD. The card stays in place as you move the camera. Phone controls and vehicle names stay visible.

[**Download Windows setup**](https://github.com/GreyTheImp/Garage-Lens/releases/download/v0.4.1/Garage-Lens-Setup.exe) · [Manual ZIP](https://github.com/GreyTheImp/Garage-Lens/releases/download/v0.4.1/Garage-Lens-0.4.1-manual.zip) · [Checksums and release notes](https://github.com/GreyTheImp/Garage-Lens/releases/tag/v0.4.1)

![Elegy Venturas BLVD selected in Scooter Bros with the Garage Lens preview on the left](docs/elegy-venturas-in-game.jpg)

*In-game screenshot on VODKA. The performance overlay was removed from the upper-left corner.*

## Install

1. Close the game and runner. Open **Garage-Lens-Setup.exe** on Windows 10 or 11 x64 with .NET Framework 4.8.
2. Choose the installation containing your runner. You can also drag its folder or executable onto the window, or use **Browse**. Check the target path before confirming.
3. If **Install VISE** appears, click it and confirm the download. Setup verifies the official [VISE 0.5.0 Windows bundle](https://github.com/letilav0/VISE/releases/tag/v0.5.0) against a pinned SHA-256 digest before installing the required components. You can skip this step if VISE is ready.
4. Click **Install Garage Lens**. Launch the game in borderless windowed mode, open Scooter Bros and highlight a vehicle. Press **Ctrl + Shift + L** to toggle previews for this session.

![English setup offering VISE when missing](docs/vise.png)

<details>
<summary>What gets installed with VISE?</summary>

Setup downloads about 5.5 MB directly from the VISE GitHub release after confirmation. It installs the core, XInput proxy, Luau plugin, two game profiles, bundle metadata and license notices. It creates a fresh `vise.ini` with overlay and Luau watch enabled. It skips the trainer, example scripts and optional plugins. VISE loads local plugins and scripts, so check the contents of the target folder first.

If another loader, a partial installation or an integrated script host is detected, setup leaves it in place. Check the runner documentation and the VISE release guide before making changes. For an existing VISE installation, check that `enable_overlay = true` is under `[vise]` in `vise.ini` and that `plugins/vise-luau.asi` is present. Click **Refresh** after making changes.

Existing installations with VISE 0.5.x metadata for 1.0.2.1 can pass the file checks. The download targets 0.5.0. Offline installation works when the required VISE components are already present.

</details>

## Runner detection

Setup looks for a local Windows runner beside the game files or in common subfolders. Select the folder that contains the executable that actually runs the game. Repeat setup for each installation.

| Runner family or example | Folder to try |
| --- | --- |
| VODKA, vodka-rdna | Runner root or `bin` |
| LARP, LARP-zer0, LARPSLOP | Runner root or `bin` |
| LARP-Nerr | `runtime\bin` |
| DILIH, Jaxe and other VISE runners | Folder containing the runner executable |
| Victory and ReVictory | `target\release` or `target\diag` |

These are detection examples. A recognized filename does not confirm in-game compatibility. Setup was checked against 16 simulated Windows layouts. Other game versions, Linux, ViceHook-only setups and integrated script hosts are outside the tested scope. No game files or runners are distributed here.

![Setup with the VISE prerequisites present](docs/installer.png)

## Portraits and controls

![Studio previews of the Elegy Venturas BLVD and Mer-Can Blast](docs/studio.png)

- **194 Studio portraits** are included. They are AI-generated from visual references. Wheels, paint, badges and other details can vary. Most special variants share the base model portrait.
- **281 catalog models** are listed in total. Availability in Scooter Bros is unconfirmed for the other 87. For optional fallback pictures, extract the manual ZIP, run `Get_Images.exe` beside `images.tsv` and copy the resulting `plugins\GarageLens\images` folder into the same location under your runner. Each PC downloads those pictures separately. Keep the cache out of shared archives.
- **Custom names** go in `plugins\GarageLens\aliases.txt`. For example, add `Laguna=comet7` for a Comet S2 named Laguna. Find model IDs in `models.txt`.
- **Position and size** are controlled by `LeftPercent`, `TopPercent` and `WidthPercent` in `plugins\GarageLens\GarageLens.ini`. Restart the game after editing settings.

Garage Lens uses local Windows OCR and outline matching on a region of the visible game window. It keeps frames and text in memory. It sends neither to a server. The companion script reports phone state and input events through VISE. The previous portrait can remain visible for up to 6.5 seconds during a loss of recognition. HDR, window occlusion, scaling and ambiguous text can affect matching. See [troubleshooting and image credits](README.txt).

## Update and uninstall

**Update / repair** keeps settings, aliases and the optional image cache. Replaced files go into a dated folder under `GarageLens-Backups`. If a file operation fails, setup attempts to restore previous files. **Uninstall** removes matching Garage Lens files and keeps changed files, backups and shared VISE components.

To undo a **fresh VISE installation made by this setup**, first check whether other mods depend on it. Close the game. If you no longer need VISE and have not upgraded it separately, back up and remove only the nine files listed in [Vise.cs](installer/Vise.cs) under `Parts`. Leave unrelated plugins and shared folders intact. Use the original installer for VISE installations managed elsewhere.

## Build and test

Use Visual Studio 2022 Build Tools with x64 C++20, Windows SDK 10.0.26100 and .NET Framework 4.8. From a PowerShell prompt in the repository root, run

```powershell
.\source\build.cmd
.\source\build-images.cmd
.\installer\build.ps1 -Test
```

The last command produces `build\Garage-Lens-Setup.exe`, downloads the pinned VISE bundle for integration tests and exercises the installer in isolated folders under `build`. Omit `-Test` for an offline build. See [README.txt](README.txt) for the optional catalog checker.

## Credits

Thanks to [VISE](https://github.com/letilav0/VISE/tree/v0.5.0) for the SDK and runner installation conventions, [GTA VI Explorer](https://six.mics.dev/vehicles) and [Leonida Hub](https://leonidahub.org/en/gallery/90-annis-venturas-blvd-elegy-gta-plus) for vehicle references. [PortRadar](https://portradar.net/) and [Kerosene](https://kerosene.gg/docs/) helped identify runner families and layouts.

Independent community project. GTA VI and its trademarks belong to their respective owners. No affiliation with Rockstar Games or Take-Two. See the [code license](LICENSE.txt), [VISE license](source/VISE-LICENSE.txt) and [full credits](README.txt). Third-party pictures are excluded from the code license.
