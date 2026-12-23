# Puao Launcher for Deep Rock Galactic

Install Vietnamese text and fonts, manage subtitles, and launch Deep Rock Galactic through Steam. The launcher interface is in Vietnamese. This English guide includes the exact labels to look for.

**[Download Puao Launcher v1.2.0 for Windows x64 (ZIP, 11.4 MB)](https://github.com/DaoHao-dev/DRG-Launcher/releases/download/v1.2.0/Puao-Launcher-v1.2.0-win-x64.zip)** · [All releases](https://github.com/DaoHao-dev/DRG-Launcher/releases)

Use the launcher ZIP for a ready-to-run copy. GitHub’s **Source code** archives contain the project files for developers.

![Puao Launcher showing the Vietnamese translation installed and the Steam play button](preview.png)

## Install the translation

You need **Deep Rock Galactic on Steam, build 27475788**, 64-bit Windows, .NET Framework 4.8, and 2.8 GB of free space on the game drive. The launcher is unsigned.

1. Start the game once, set its language to **English**, then close it. Back up your saves.
2. Extract the downloaded ZIP and open **Puao Launcher.exe**. If prompted, click **Chọn thư mục** and select the `Deep Rock Galactic` folder or its `FSD` subfolder.
3. Open **•••** and click **Cài Việt hóa**. Wait for the installation to finish, then click **Cài phông chữ** for Vietnamese accents.
4. Press **Esc** to return. **Đã cài Việt hóa** means the translation is installed. Click **Chơi qua Steam** to play.

The patch edits the English text in the game archive. Keep the in-game language set to English. The translation uses VinAI Translate and changes 15,454 text entries. Some lines remain in English. Voice acting and artwork are unchanged.

## Optional settings

Open **•••** with the game closed. Each setting works independently.

| Menu label | What it does |
| --- | --- |
| Phụ đề hội thoại | Turns dialogue subtitles on or off. |
| Trang phục & skin | Creates a separate `ThuSkin` save slot for trying cosmetics. Steam Cloud may sync the slot. Paid DLC stays locked. |
| Phòng 6 người | Offers an experimental six-player lobby using DRGToSau and [UE4SS 4.0.0](https://github.com/UE4SS-RE/RE-UE4SS/releases/tag/v4.0.0). |

**Experimental co-op** requires a third-party loader that runs with the game. Review the installation prompt before continuing. The host presses **Ctrl + F6** at the Space Rig before creating a friends-only lobby. **Shift + F6** restores the previous limit for that session. Six simultaneous players have yet to be verified. Avoid using this feature with More Players Balanced.

## Undo changes or troubleshoot

- **Restore English and the original fonts** by selecting **Về tiếng Anh** and **Về font gốc** with the game closed.
- **Disable co-op** by selecting **Tắt co-op**. Return to your original save in the game's save manager if you used the cosmetics slot.
- **After a Steam update**, click **Quét lại** to rescan. Updates and file verification may reset the translation. If the build no longer matches, wait for a compatible release.
- The launcher stores backups in `FSD\Saved\DRGLauncher\Backup`.

<details>
<summary>Verify the ZIP download</summary>

Run this command in PowerShell from your downloads folder.

```powershell
Get-FileHash .\Puao-Launcher-v1.2.0-win-x64.zip -Algorithm SHA256
```

Expected SHA-256 for v1.2.0

```text
3e76f07887c3617bf7b365af29dd0f5467d6451cdbb92c12eb539149783d0254
```
</details>

<details>
<summary>Build from source</summary>

On 64-bit Windows with .NET Framework 4.8, run the following command in the repository folder.

```powershell
.\build.ps1 -Test
```

The script builds `out\public\DRG Launcher.exe` and checks the home screen, settings, and dialogs without changing your game. The source-only build can launch the game and manage subtitles. Translation, fonts, and cosmetics require additional resources. Co-op requires a compatible UE4SS installation.

If you maintain the matching `pack.gz`, `wardrobe.gz`, and `runtime.zip` files, pass their directory with `-DataDir`. The script checks their hashes before producing the full build in `out\local`.
</details>

---

Unofficial project by **Puao**. Deep Rock Galactic is required and sold separately. The launcher reads artwork from your local Steam library. The download includes the [UE4SS license](LICENSE-UE4SS.txt) and the font licenses for Oswald and Tektur.
