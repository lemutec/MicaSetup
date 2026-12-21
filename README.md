![logo64](https://raw.githubusercontent.com/lemutec/MicaSetup/refs/heads/v2/branding/logo64.png)

[![GitHub license](https://img.shields.io/github/license/lemutec/MicaSetup)](https://github.com/lemutec/MicaSetup/blob/v2/LICENSE) [![NuGet](https://img.shields.io/nuget/v/MicaSetup.Tools.svg)](https://nuget.org/packages/MicaSetup.Tools) [![Actions](https://github.com/lemutec/MicaSetup/actions/workflows/micasetup.yml/badge.svg)](https://github.com/lemutec/MicaSetup/actions/workflows/micasetup.yml) [![Platform](https://img.shields.io/badge/platform-Windows-blue?logo=windowsxp&color=1E9BFA)](https://dotnet.microsoft.com/zh-cn/download/dotnet/latest/runtime)

# 📦MicaSetup

MicaSetup is a universal advanced installation package generation tool project that supports various features and allows customization of the full entire installation process.

## 🔣Toolkits

| Toolkits | Description                                               | GUI               | CLI               |
| -------- | --------------------------------------------------------- | ----------------- | ----------------- |
| CheckVer | Print dependency DLL versions, including Costura embeds.  | /                 | Ready             |
| MakeIcon | Create setup and uninst icon, both *.png and *.ico.       | Ready             | Ready             |
| MakeMica | Build a package installer using configuration JSON file.  | Under development | Under development |
| MakeMui  | A GUI for editing the multi-language XAML resource files. | Under development | /                 |

## 🌒ScreenShots

<img src="https://raw.githubusercontent.com/lemutec/MicaSetup/refs/heads/v2/assets/image-20240520214715174.png" alt="image-20240520214715174" style="zoom: 80%;" />

<img src="https://raw.githubusercontent.com/lemutec/MicaSetup/refs/heads/v2/assets/image-20240520214758733.png" alt="image-20240520214758733" style="zoom:80%;" />

## 💡Features

### 🌟Advanced Features

| Features            | Completion | Addition                                                     |
| ------------------- | ---------- | ------------------------------------------------------------ |
| Mica Backdrop       | ☑          | Support Windows11 Mica Backdrop.                             |
| Theme               | ☑          | Support Dark and Light theme.                                |
| Archive File        | ☑          | Pack your app with `7z.exe`, so it's easy to customize your archive file or not. |
| Animations          | ☑          | Support a lot of advanced animations.<br />Such as Indeterminate ProgressBar, supported when your installation is no progress hint. |
| ~~Notification~~    | ~~☑~~      | ~~Windows10 (or higher) Notification.~~                      |
| HiDPI               | ☑          | Support to process DPI awareness.                            |
| Firewall            | ☑          | Support allows your app to access the Network through Windows Firewall Policy. |
| Anti Unpacking      | ☑          | Support encryption type archive file package.<br />Needs create your app archive file with password firstly.<br />Also can sign your setup program by `.snk`. |
| .NET SDKs Installer | 🔲          | Auto detect and install the .NET/.NET Core/.NET Framework Runtime.<br />[Download .NET SDKs for Visual Studio](https://dotnet.microsoft.com/en-us/download/visual-studio-sdks) |
| MSIX Installer      | 🔲          | Using MSIX package instead of archive file.<br />Provide the function the same as following command.<br />`certmgr.exe -add app.cer -s -r localMachine AuthRoot`. |
| Online Installer    | 🔲          | Using Network instead of archive file.                       |

### ✨General Features

| Features           | Completion | Addition                                                     |
| ------------------ | ---------- | ------------------------------------------------------------ |
| Host Builder       | ☑          | Support a simple HostBuilder for handling setup configs.     |
| Debugger           | ☑          | Unlike other installation architectures, too difficult to debug.<br />Support using VS2022 (or higher) to debug codes. |
| WindowChrome       | ☑          | Support WindowChrome to keep native window style instead of borderless style. |
| Shortcut           | ☑          | Support to create your app shortcut (`.lnk`).                |
| Fork Process       | ☑          | Support setup process forked itself to avoid the file lock.  |
| Folder Picker      | ☑          | Support advanced Folder Picker by `WindowsAPICodePack-Shell`. |
| Globalization      | ☑          | Default packed UI languages: `en`, `zh-Hans`, `zh-Hant`, `ja`. Set `micasetup.json` `SupportLanguages` to both pack and enable more (e.g. `["en","de","zh-Hans"]`). Or set MSBuild `SupportedLanguages` alone (e.g. `*` for all, or `en;zh-Hans;ja;de`). |
| Registry           | ☑          | Support x86/x64 registry.                                    |
| Create StartMenu   | ☑          | Support to create Start Menu in system folder.               |
| Create QuickLaunch | ☑          | Support to create Quick Launch shortcut (`.lnk`).<br />Quick Launch has been obsoleted since Windows 10. |
| Create Uninst      | ☑          | Support to create `Uninst.exe` for system uninstallation.    |
| Delay Uninst       | ☑          | Support to delete file delay until reboot.<br />Useful for handling when uninst files fails. |
| Auto Run           | ☑          | Support to make your installed app auto run.                 |
| Security Control   | ☑          | Support to make your installed path Allow Full File Security. |
| Install Font       | 🔲          | Support to install your fonts into system.                   |
| Install Silent     | ☑          | Support silent installation using CLI `/q` or `/s`.<br />Useful for auto updating in the background. |
| Install Passive    | ☑          | Support progress-only installation using CLI `/p`.<br />Useful for auto updating in the foreground. |

## 🎛️Personalized Controls

| Controls           | Completion | Addition                                          |
| ------------------ | ---------- | ------------------------------------------------- |
| WindowX            | ☑          | Support Mica Backdrop.<br />Support WindowChrome. |
| SetupProgressBar   | ☑          | Support Indeterminate Animation.                  |
| MessageBoxX        | ☑          | Simple MessageBox instead of Classics.            |
| SmoothScrollViewer | ☑          | Support smoothly scrolling.                       |

## 😋Demos

> The programs using MicaSetup.

[QL-Win/QuickLook](https://github.com/QL-Win/QuickLook) (Recommended)

[GenshinMatrix/Fischless.Relauncher](https://github.com/GenshinMatrix/Fischless.Relauncher)

[lemutec/LyricStudio](https://github.com/lemutec/LyricStudio)

[GenshinMatrix/Fischless](https://github.com/GenshinMatrix/Fischless)

## 📖Usage & Wikis

### Build via NuGet package

```xml
<ItemGroup>
    <PackageReference Include="MicaSetup.Tools" Version="2.5.0" />
</ItemGroup>
```

and then you can use `makemica.exe` and `7z.exe` from NuGet cache directory in your PowerShell script.

```powershell
Write-Host "Get NuGet global package cache directory"
$globalPackages = (dotnet nuget locals global-packages --list) -split ":\s*", 2 | Select-Object -Last 1
$sevenZip = Join-Path $globalPackages "micasetup.tools\2.5.0\build\bin\7z.exe"
$exePath = Join-Path $globalPackages "micasetup.tools\2.5.0\build\makemica.exe"

Write-Host "7z packing"
& $sevenZip a $package7z ".\*" -t7z -mx=5 -mf=BCJ2 -r -y

Write-Host "Installer building"
# Ensure your micasetup.json file here
& $exePath
```

### Command line of Setup and Uninst

```bash
MicaSetup.exe /q /d "C:\Program Files\MicaApp" /norestart LOGGING=1
Uninst.exe /p
```

| Options                         | Description                                                  |
| ------------------------------- | ------------------------------------------------------------ |
| `/i`                            | Install. Only accepted by Setup and can be omitted.         |
| `/x`                            | Uninstall. Only accepted by Uninst and can be omitted.      |
| `/d=<path>` or `/d <path>`      | Install location. `KeyName` is appended when the path does not end with it, same as the UI.<br />Default is the same as the UI without changes. |
| `/q` or `/s`                    | Quiet mode, no UI at all. The app will not be launched after installation. |
| `/p`                            | Passive mode, only shows the progress page and closes when completed. |
| `/norestart`                    | Never restart the system. Exits with `3010` when a restart is required.<br />Takes precedence over `/forcerestart`. This is also the default behavior. |
| `/forcerestart`                 | Always restart the system after a successful operation in quiet or passive mode, same as msiexec. |
| `NAME=value`                    | Public properties. Supported properties are listed below.    |

| Properties                      | Description                                                  |
| ------------------------------- | ------------------------------------------------------------ |
| `LOGGING=1`                     | Write the log file to `%USERPROFILE%\Documents\MicaSetup\yyyyMMdd.log`.<br />Accepts `1`, `true`, `yes` or `on`. |

Options and property names are case-insensitive.

> [!NOTE]
> Quiet and passive modes skip the wizard pages, so the license agreement is not shown and is treated as accepted, same as `msiexec`.

| Exit codes | Description                                                  |
| ---------- | ------------------------------------------------------------ |
| `0`        | Success.                                                     |
| `1`        | Failure, such as invalid arguments, insufficient free space or locked files. Use `LOGGING=1` for details. |
| `1602`     | User cancelled the UAC prompt in quiet or passive mode, or in full UI when `IsAllowElevationFallback` is false. |
| `1618`     | Another Setup or Uninst is already running in quiet or passive mode. |
| `1641`     | Restart initiated by `/forcerestart`.                        |
| `3010`     | Restart required to complete the operation.                  |

### Installation checks and diagnostics

Before closing applications or removing files from an existing installation, Setup checks that the package contains a nonempty main executable and that no two files resolve to the same Windows path. When creating an uninstaller, Setup checks that the embedded uninstaller is present and nonempty and reserves `Uninst.exe`. It reserves `Uninst.dat` when storing uninstall information on disk. After closing the applications listed in `CloseApplications`, Setup checks for exclusive write access to the existing main executable and any uninstall files it will replace. If a directory occupies one of these paths or a file is locked, Setup stops before removing old files.

After extraction, Setup verifies file presence and byte counts against the package directory, including empty files. It also checks the uninstaller when enabled. Extra files in the destination folder do not affect verification.

If extraction, verification, or writing required uninstall information fails, the wizard displays an error and exits without launching the app. Quiet and passive installs return `1` without a dialog. Files written before the failure may remain in the destination folder.

Run Setup with `LOGGING=1` to record file counts, byte totals, and exceptions in Release builds. For a failed write, look for `[Extract]` and the entry name. For a missing or truncated file, look for `[Verify]`. An `ActualSize` of `-1` means the file was missing or its size could not be read. Review paths and other personal information before sharing a log.

### Usage of `fetchver`

```bash
@echo off
for /f "tokens=* delims=" %%i in ('fetchver.exe /v3 "fetchver.exe"') do set fetchver=%%i
@echo The result is: %fetchver%
@pause
```

Support options: v1, v2, v3, v4

### Usage of `checkver`

```bash
checkver "path\to\app.exe"
```

Prints dependency information for the given executable or DLL:

- Managed assembly references and their versions. When the DLL is next to the file, its file version is included.
- Native import libraries.
- Assemblies embedded by Costura.Fody (`costura.*.dll` / `costura.*.dll.compressed`, including `costura_win_x86` / `costura_win_x64` / `costura_win_arm64`), with the assembly version and file version read from the embedded payload.

## 🎃Developer

### ⚙️Debug Codes

Run the `setup_dummy.cmd` for creating some dummy things used in project.

Such as `publish.7z` as your app published package and full size font used in Setup programs.

And then Run VS2026 (or higher) as Admin to open the `.slnx`.

### 📦Create Setup

Run the `setup_build.cmd` for building the full Setup programs.

Command Flow:

1. Build my app, named `MicaApp` using `dotnet publish`.
2. Pack my app using `7z.exe`.
3. Build Uninst, named `Uninst.exe` using `msbuild`.
4. Build Setup, named `MicaSetup.exe` using `msbuild`.

## 🚀Contributes

🈺Welcome PRs, issues, wikis, demos.

## 🌟Components

Including follow [components](COMPONENTS.md).

## 📑License

This software codes are licensed under the [MIT](LICENSE) License.

