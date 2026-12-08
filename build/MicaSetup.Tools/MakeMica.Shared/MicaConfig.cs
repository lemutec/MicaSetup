namespace MakeMica.Shared;

public class MicaConfig
{
    /// <summary>
    /// The minimal required version of makemica tool.
    /// When set, makemica will exit with error if its version is lower than this value.
    /// When null, no version check is performed.
    /// </summary>
    public string? MinimalVersion { get; set; } = null;

    /// <summary>
    /// The template file location.
    /// When `.dist` dir is empty, extract it to `.dist`.
    /// Support 7z/zip template.
    /// </summary>
    public string Template { get; set; } = "${MicaDir}/template/default.7z";

    /// <summary>
    /// The package file location.
    /// Support 7z/zip file.
    /// </summary>
    public string Package { get; set; } = "./publish.7z";

    /// <summary>
    /// The output setup file location.
    /// </summary>
    public string Output { get; set; } = "./${AppName}Setup_v${Version}.exe";

    /// <summary>
    /// The display name of register.
    /// </summary>
    public string AppName { get; set; } = "MicaApp";

    /// <summary>
    /// The key name of register.
    /// </summary>
    public string KeyName { get; set; } = "MicaApp";

    /// <summary>
    /// Your application location in package.
    /// </summary>
    public string ExeName { get; set; } = "MicaApp.exe";

    /// <summary>
    /// The publisher name of register.
    /// </summary>
    public string Publisher { get; set; } = "Lemutec";

    /// <summary>
    /// Target setup and display version of register.
    /// </summary>
    public string Version { get; set; } = "1.0.0";

    /// <summary>
    /// .NET Framework version.
    /// Only support `net472`, `net48` and `net481`.
    /// </summary>
    public string TargetFramework { get; set; } = "net472";

    /// <summary>
    /// Assembly GUID for the setup.
    /// </summary>
    public string Guid { get; set; } = "00000000-0000-0000-0000-000000000000";

    /// <summary>
    /// The main icon location.
    /// Only support extension file of png/ico.
    /// When null, use internal main icon.
    /// </summary>
    public string? Favicon { get; set; } = null;

    /// <summary>
    /// The setup icon location.
    /// Only support extension file of png/ico.
    /// When null, use internal setup icon.
    /// </summary>
    public string? Icon { get; set; } = null;

    /// <summary>
    /// The uninst icon location.
    /// Only support extension file of png/ico.
    /// When null, use internal uninst icon.
    /// </summary>
    public string? UnIcon { get; set; } = null;

    /// <summary>
    /// The setup LICENSE file location.
    /// UTF-8 is needed.
    /// When null, use internal license file.
    /// </summary>
    public string? LicenseFile { get; set; } = null;

    /// <summary>
    /// The setup LICENSE text.
    /// When null, use license file.
    /// </summary>
    public string? License { get; set; } = null;

    /// <summary>
    /// The license file type. Default is "txt", optional "rtf".
    /// When null, defaults to "txt".
    /// </summary>
    public string? LicenseType { get; set; } = null;

    /// <summary>
    /// Indicate the permissions of setup and uninst.
    /// Only support `admin` and `user`.
    /// When user, need to know the following.
    ///     1. The setup and uninst will not require admin permissions.
    ///     2. The options that require admin permissions will be invalid.
    ///     3. The setup will create a file named `uninst.dat` for uninst.
    /// </summary>
    public string RequestExecutionLevel { get; set; } = "admin";

    /// <summary>
    /// The mutex name used for single instance.
    /// When null, use the auto name based on key name.
    /// </summary>
    public string? SingleInstanceMutex { get; set; } = null;

    /// <summary>
    /// <see cref="MicaSetup.Option.IsCreateDesktopShortcut"/>
    /// </summary>
    public bool IsCreateDesktopShortcut { get; set; } = true;

    /// <summary>
    /// <see cref="MicaSetup.Option.IsCreateUninst"/>
    /// </summary>
    public bool IsCreateUninst { get; set; } = true;

    /// <summary>
    /// <see cref="MicaSetup.Option.IsUninstLower"/>
    /// </summary>
    public bool IsUninstLower { get; set; } = false;

    /// <summary>
    /// <see cref="MicaSetup.Option.IsCreateStartMenu"/>
    /// </summary>
    public bool IsCreateStartMenu { get; set; } = true;

    /// <summary>
    /// <see cref="MicaSetup.Option.IsPinToStartMenu"/>
    /// </summary>
    public bool IsPinToStartMenu { get; set; } = false;

    /// <summary>
    /// <see cref="MicaSetup.Option.IsCreateQuickLaunch"/>
    /// </summary>
    public bool IsCreateQuickLaunch { get; set; } = true;

    /// <summary>
    /// <see cref="MicaSetup.Option.IsCreateRegistryKeys"/>
    /// </summary>
    public bool IsCreateRegistryKeys { get; set; } = true;

    /// <summary>
    /// <see cref="MicaSetup.Option.IsCreateAsAutoRun"/>
    /// </summary>
    public bool IsCreateAsAutoRun { get; set; } = true;

    /// <summary>
    /// <see cref="MicaSetup.Option.IsCustomizeVisiableAutoRun"/>
    /// </summary>
    public bool IsCustomizeVisiableAutoRun { get; set; } = true;

    /// <summary>
    /// <see cref="MicaSetup.Option.AutoRunLaunchCommand"/>
    /// </summary>
    public string AutoRunLaunchCommand { get; set; } = "-autostart";

    /// <summary>
    /// <see cref="MicaSetup.Option.IsUseFolderPickerPreferClassic"/>
    /// </summary>
    public bool IsUseFolderPickerPreferClassic { get; set; } = false;

    /// <summary>
    /// <see cref="MicaSetup.Option.IsUseInstallPathPreferX86"/>
    /// </summary>
    public bool IsUseInstallPathPreferX86 { get; set; } = false;

    /// <summary>
    /// <see cref="MicaSetup.Option.IsUseInstallPathPreferAppDataLocalPrograms"/>
    /// </summary>
    public bool IsUseInstallPathPreferAppDataLocalPrograms { get; set; } = false;

    /// <summary>
    /// <see cref="MicaSetup.Option.IsUseInstallPathPreferAppDataRoaming"/>
    /// </summary>
    public bool IsUseInstallPathPreferAppDataRoaming { get; set; } = false;

    /// <summary>
    /// <see cref="MicaSetup.Option.IsUseRegistryPreferX86"/>
    /// </summary>
    public bool? IsUseRegistryPreferX86 { get; set; } = null!;

    /// <summary>
    /// <see cref="MicaSetup.Option.IsAllowFullFolderSecurity"/>
    /// </summary>
    public bool IsAllowFullFolderSecurity { get; set; } = true;

    /// <summary>
    /// <see cref="MicaSetup.Option.IsAllowFirewall"/>
    /// </summary>
    public bool IsAllowFirewall { get; set; } = true;

    /// <summary>
    /// <see cref="MicaSetup.Option.IsAllowElevationFallback"/>
    /// </summary>
    public bool IsAllowElevationFallback { get; set; } = true;

    /// <summary>
    /// <see cref="MicaSetup.Option.IsForceOpenAsNormalUser"/>
    /// </summary>
    public bool IsForceOpenAsNormalUser { get; set; } = false;

    /// <summary>
    /// <see cref="MicaSetup.Option.IsRefreshExplorer"/>
    /// </summary>
    public bool IsRefreshExplorer { get; set; } = true;

    /// <summary>
    /// <see cref="MicaSetup.Option.IsInstallCertificate"/>
    /// </summary>
    public bool IsInstallCertificate { get; set; } = false;

    /// <summary>
    /// <see cref="MicaSetup.Option.IsEnableUninstallDelayUntilReboot"/>
    /// </summary>
    public bool IsEnableUninstallDelayUntilReboot { get; set; } = true;

    /// <summary>
    /// <see cref="MicaSetup.Option.OverlayInstallRemoveExt"/>
    /// </summary>
    public string OverlayInstallRemoveExt { get; set; } = "exe,dll,pdb";

    /// <summary>
    /// <see cref="MicaSetup.Option.OverlayInstallRemovePatterns"/>
    /// Relative path globs (gitignore-like). Positive = delete; prefix "!" = keep.
    /// Example: ["temp/**", "*.log", "!logs/*.log"]
    /// </summary>
    public string[]? OverlayInstallRemovePatterns { get; set; } = null;

    /// <summary>
    /// <see cref="MicaSetup.Option.UnpackingPassword"/>
    /// </summary>
    public string? UnpackingPassword { get; set; } = null;

    /// <summary>
    /// Indicates whether to use temporary path fork relaunching
    /// </summary>
    public bool IsUseTempPathFork { get; set; } = true;

    /// <summary>
    /// Indicates whether to add environment variable
    /// </summary>
    public bool IsEnvironmentVariable { get; set; } = false;

    /// <summary>
    /// <see cref="MicaSetup.Option.MessageOfPage1"/>
    /// </summary>
    public string? MessageOfPage1 { get; set; } = null;

    /// <summary>
    /// <see cref="MicaSetup.Option.MessageOfPage2"/>
    /// </summary>
    public string? MessageOfPage2 { get; set; } = null;

    /// <summary>
    /// <see cref="MicaSetup.Option.MessageOfPage3"/>
    /// </summary>
    public string? MessageOfPage3 { get; set; } = null;

    /// <summary>
    /// A list of applications to close before install/upgrade/uninstall begins.
    /// Equivalent to WiX util:CloseApplication.
    /// When null or empty, no applications are closed.
    /// </summary>
    public CloseApplicationItem[]? CloseApplications { get; set; } = null;

    /// <summary>
    /// <see cref="MicaSetup.Option.SupportLanguages"/>
    /// UI cultures to enable at runtime and pack into the exe (e.g. ["en", "de", "zh-Hans"]).
    /// null: leave template defaults (pack/runtime: en, zh-Hans, zh-Hant, ja).
    /// Non-empty: whitelist these cultures for runtime, and set MSBuild SupportedLanguages
    /// so the matching language/license resources are packed; "en" remains the fallback.
    /// </summary>
    public string[]? SupportLanguages { get; set; } = null;
}

/// <summary>
/// Describes a single application to close before the setup operation.
/// Mirrors the properties of WiX util:CloseApplication.
/// </summary>
public class CloseApplicationItem
{
    /// <summary>
    /// The process executable name to close, e.g. "QuickLook.exe".
    /// </summary>
    public string Target { get; set; } = string.Empty;

    /// <summary>
    /// Human-readable label shown in logs/UI when the application is running.
    /// Equivalent to WiX CloseApplication Description. Not used for process matching.
    /// </summary>
    public string? Description { get; set; } = null;

    /// <summary>
    /// Optional window title filter (case-insensitive substring match).
    /// When set, only processes whose MainWindowTitle contains this string are closed.
    /// In WPF this corresponds to Window.Title. MicaSetup-specific extension.
    /// </summary>
    public string? WindowTitle { get; set; } = null;

    /// <summary>
    /// When true, sends WM_CLOSE to the main window for a graceful shutdown before killing.
    /// Equivalent to WiX CloseMessage="yes". Default: true.
    /// </summary>
    public bool CloseMessage { get; set; } = true;

    /// <summary>
    /// Reserved for future use (reboot prompt on failure).
    /// Equivalent to WiX RebootPrompt. Default: false.
    /// </summary>
    public bool RebootPrompt { get; set; } = false;

    /// <summary>
    /// When true, forcibly terminates the process if graceful close times out.
    /// Equivalent to WiX TerminateProcess="1". Default: true.
    /// </summary>
    public bool TerminateProcess { get; set; } = true;

    /// <summary>
    /// Seconds to wait for graceful exit before killing. Default: 5.
    /// </summary>
    public int Timeout { get; set; } = 5;
}
