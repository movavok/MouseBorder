# MouseBorder

MouseBorder is a small Windows tray utility for [PowerToys Mouse Without Borders](https://learn.microsoft.com/windows/powertoys/mouse-without-borders). When control moves to another PC, MouseBorder briefly outlines the active display so you can see where your mouse and keyboard are headed.

The default border is **green (`#22C55E`), 3 physical pixels wide, and visible for 10 seconds**. It disappears when control leaves the PC, passes clicks through, and never takes focus.

## Install

1. On both PCs, set up PowerToys Mouse Without Borders. Leave **Hide mouse at the screen's edge** enabled for the most reliable detection on the PC with the physical mouse.
2. Download `MouseBorder-win-x64.zip` from [Releases](https://github.com/movavok/MouseBorder/releases/latest). Extract **all** files to `%LOCALAPPDATA%\Programs\MouseBorder` on each PC.
3. Run `MouseBorder.exe`. Right-click the tray icon (look under `^` if it is hidden), choose **Test border**, then move the cursor between PCs.

The release is self-contained and needs neither a separate .NET installation nor administrator privileges. It requires x64 Windows on a [version supported by .NET 10](https://learn.microsoft.com/dotnet/core/install/windows#supported-versions).

## Tray controls

| Item | Action |
| --- | --- |
| **Enabled** | Toggle automatic detection. |
| **Test border** | Preview the border on the display under the cursor, even with detection disabled. |
| **Settings** | Set color, thickness (1–32 physical pixels), duration (1–120 seconds), opacity (5–100%), and startup. |
| **Start with Windows** | Launch at sign-in for the current user. Off by default. |
| **Exit** | Close MouseBorder. |

Settings are stored in `%LOCALAPPDATA%\MouseBorder\settings.json`. To update, choose **Exit** before replacing the files. To uninstall, turn off **Start with Windows**, choose **Exit**, and delete the program folder. Delete `%LOCALAPPDATA%\MouseBorder` as well if you want to remove your settings.

## Compatibility

PowerToys does not expose a public handoff event. MouseBorder observes the MWB Helper's small status window on the controller PC and uses MWB's cursor parking and injected mouse input as additional signals. It draws only while the border is visible, makes no network requests, and does not modify PowerToys.

The implementation was checked against [upstream source](https://github.com/microsoft/PowerToys/tree/6cd203570ef41754ef5f34e799ced0bd14e78771/src/modules/MouseWithoutBorders) and tested with PowerToys `0.102.3290.0`. Future PowerToys changes may affect detection. Other software that injects mouse input in the same pattern can cause a false trigger. A handoff without a recognizable local signal can be missed; if the network drops without emitting a local signal, an existing border expires on its timer. Secure Desktop/UAC, exclusive fullscreen, and MWB's simultaneous-control mode are outside the supported scenarios.

In one Windows 11 x64 test at 1920×1080 and 125% scaling, the border measured 3 physical pixels and passed Windows hit-testing without moving focus. A 30-second idle sample measured **0 ms of process CPU time**, a **47.67 MiB working set**, and **10.70 MiB private memory**.

## Build from source

Install the .NET 10 SDK, then run these commands from the repository root:

```powershell
dotnet build MouseBorder.slnx -c Release
dotnet run --project tests/MouseBorder.Tests -c Release
dotnet publish src/MouseBorder -c Release -r win-x64 --self-contained true -o artifacts/win-x64 -p:DebugType=None -p:DebugSymbols=false
```

The app uses C#, WinForms, and Win32 with no third-party NuGet dependencies. MouseBorder is an independent companion and is not affiliated with Microsoft or PowerToys.

## Українською

MouseBorder показує зелену рамку на активному екрані, коли Mouse Without Borders перемикає керування між ПК. Щоб встановити утиліту, розпакуйте весь архів `MouseBorder-win-x64.zip` із [Releases](https://github.com/movavok/MouseBorder/releases/latest) у `%LOCALAPPDATA%\Programs\MouseBorder` **на обох комп’ютерах** і запустіть `MouseBorder.exe`.

У треї виберіть **Test border** для перевірки, **Settings** для налаштування рамки та **Start with Windows** для автозапуску. Для видалення вимкніть автозапуск, виберіть **Exit** і видаліть папку програми. За потреби видаліть і налаштування: `%LOCALAPPDATA%\MouseBorder`.
