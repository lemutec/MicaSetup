using PureSharpCompress.Common;
using PureSharpCompress.Readers;
using System;
using System.Collections.Generic;
using System.IO;

namespace MicaSetup.Helper;

public static class InstallHelper
{
    private static bool UseUninstallRegistry => Option.Current.IsCreateRegistryKeys && RuntimeHelper.IsElevated;
    private static string UninstallerName => Option.Current.IsUninstLower ? "uninst.exe" : "Uninst.exe";

    private static void PrepareForExtraction(IReadOnlyDictionary<string, long?> targets)
    {
        string directory = Option.Current.InstallLocation;
        string executable = Path.GetFullPath(Path.Combine(directory, Option.Current.ExeName));
        if (!targets.TryGetValue(executable, out long? size) || size is not > 0)
        {
            throw new InstallFileException(Option.Current.ExeName, $"[Verify] Missing or empty main executable '{Option.Current.ExeName}'");
        }

        List<string> uninstallFiles = [];
        if (Option.Current.IsCreateUninst)
        {
            uninstallFiles.Add(UninstallerName);
            if (!UseUninstallRegistry)
            {
                uninstallFiles.Add("Uninst.dat");
            }
        }

        foreach (string name in uninstallFiles)
        {
            if (targets.ContainsKey(Path.GetFullPath(Path.Combine(directory, name))))
            {
                throw new IOException($"[Verify] Package conflicts with reserved uninstall path '{name}'");
            }
        }

        if (Option.Current.CloseApplications.Length > 0)
        {
            CloseApplicationHelper.CloseApplications();
        }

        CheckWritable(Option.Current.ExeName);
        foreach (string name in uninstallFiles)
        {
            CheckWritable(name);
        }

        CreateOrCleanDirectory(directory);

        void CheckWritable(string name)
        {
            string path = Path.Combine(directory, name);
            if (Directory.Exists(path))
            {
                throw new IOException($"[PrepareInstall] A directory already exists at '{path}'.");
            }
            if (!FileWritableHelper.CheckWritable(path, FileShare.None))
            {
                throw new InstallFileLockedException(name);
            }
        }
    }

    private static void CreateOrCleanDirectory(string directory)
    {
        if (!Directory.Exists(directory))
        {
            _ = Directory.CreateDirectory(directory);
        }
        else
        {
            OverlayInstallRemovePatternMatcher? patternMatcher = null;
            if (Option.Current.OverlayInstallRemovePatterns is { Length: > 0 })
            {
                patternMatcher = new OverlayInstallRemovePatternMatcher(Option.Current.OverlayInstallRemovePatterns);
                if (patternMatcher.IsEmpty)
                {
                    patternMatcher = null;
                }
            }

            if (!string.IsNullOrWhiteSpace(Option.Current.OverlayInstallRemoveExt))
            {
                HashSet<string> extFilters = new(StringComparer.OrdinalIgnoreCase);

                foreach (string extFilter in Option.Current.OverlayInstallRemoveExt.Split(','))
                {
                    string ext = extFilter.Trim();
                    if (string.IsNullOrEmpty(ext))
                    {
                        continue;
                    }

                    if (ext.StartsWith("."))
                    {
                        ext = ext.Substring(1);
                    }

                    if (!string.IsNullOrEmpty(ext))
                    {
                        _ = extFilters.Add(ext);
                    }
                }

                foreach (string file in Directory.GetFiles(directory, "*", SearchOption.AllDirectories))
                {
                    FileInfo fileInfo = new(file);
                    string fileExt = fileInfo.Extension.TrimStart('.');

                    if (string.IsNullOrEmpty(fileExt) || !extFilters.Contains(fileExt))
                    {
                        continue;
                    }

                    // Patterns "!" keep rules can veto Ext deletes
                    if (patternMatcher != null && patternMatcher.HasKeepPatterns)
                    {
                        string relativePath = OverlayInstallRemovePatternMatcher.GetRelativePath(directory, file);
                        if (patternMatcher.IsKept(relativePath))
                        {
                            continue;
                        }
                    }

                    try
                    {
                        File.Delete(file);
                    }
                    catch (Exception e)
                    {
                        Logger.Warning(e);
                    }
                }
            }

            if (patternMatcher != null)
            {
                foreach (string file in Directory.GetFiles(directory, "*", SearchOption.AllDirectories))
                {
                    string relativePath = OverlayInstallRemovePatternMatcher.GetRelativePath(directory, file);

                    if (!patternMatcher.ShouldRemove(relativePath))
                    {
                        continue;
                    }

                    try
                    {
                        File.Delete(file);
                    }
                    catch (Exception e)
                    {
                        Logger.Warning(e);
                    }
                }
            }

            if (Option.Current.OverlayInstallRemoveHandler != null
                && !Option.Current.OverlayInstallRemoveHandler.IsEmpty)
            {
                foreach (string file in Directory.GetFiles(directory, "*", SearchOption.AllDirectories))
                {
                    FileInfo fileInfo = new(file);

                    try
                    {
                        bool toRemove = Option.Current.OverlayInstallRemoveHandler.ToRemove(fileInfo);

                        if (toRemove)
                        {
                            File.Delete(file);
                        }
                    }
                    catch (Exception e)
                    {
                        Logger.Warning(e);
                    }
                }
            }
        }
    }

    public static void Install(Stream archiveStream, Action<double, string> progressCallback = null!)
    {
        using Stream? uninstStream = Option.Current.IsCreateUninst
            ? ResourceHelper.GetStream("pack://application:,,,/MicaSetup;component/Resources/Setups/Uninst.exe")
            : null;
        Install(archiveStream, uninstStream, progressCallback);
    }

    public static void Install(Stream archiveStream, Stream? uninstStream, Action<double, string> progressCallback)
    {
        if (Option.Current.IsCreateUninst)
        {
            ValidateUninstaller(uninstStream);
        }

        ReaderOptions readerOptions = new()
        {
            LookForHeader = true,
            Password = string.IsNullOrEmpty(Option.Current.UnpackingPassword) ? null! : Option.Current.UnpackingPassword,
        };

        ExtractionOptions extractionOptions = new()
        {
            ExtractFullPath = true,
            Overwrite = true,
            PreserveAttributes = false,
            PreserveFileTime = true,
        };

        string installDirectory = Option.Current.InstallLocation;
        HashSet<string> uninstallData = ArchiveFileHelper.ExtractAll(
            installDirectory, archiveStream, progressCallback, readerOptions, extractionOptions, PrepareForExtraction);

        if (uninstStream != null)
        {
            CreateUninst(uninstStream);
        }

        if (UseUninstallRegistry)
        {
            UninstallInfo info = new()
            {
                KeyName = Option.Current.KeyName,
                DisplayName = Option.Current.DisplayName,
                DisplayVersion = Option.Current.DisplayVersion,
                InstallLocation = Option.Current.InstallLocation,
                Publisher = Option.Current.Publisher,
                UninstallString = Option.Current.UninstallString,
                SystemComponent = Option.Current.SystemComponent,
            };

            if (string.IsNullOrWhiteSpace(Option.Current.DisplayIcon))
            {
                info.DisplayIcon = Path.Combine(Option.Current.InstallLocation, Option.Current.ExeName);
            }
            else
            {
                info.DisplayIcon = Path.Combine(Option.Current.InstallLocation, Option.Current.DisplayIcon);
            }
            info.UninstallString ??= Path.Combine(Option.Current.InstallLocation, "Uninst.exe");
            info.UninstallData = string.Join("|", uninstallData); // The  '|' is a good split char for file path.

            RegistyUninstallHelper.Write(info);
        }
        else if (Option.Current.IsCreateUninst)
        {
            string path = Path.Combine(installDirectory, "Uninst.dat");
            File.Delete(path);
            File.WriteAllText(path, string.Join("|", uninstallData));
        }

        if (Option.Current.IsInstallCertificate)
        {
            try
            {
                if (RuntimeHelper.IsElevated)
                {
                    byte[] cer = ResourceHelper.GetBytes("pack://application:,,,/MicaSetup;component/Resources/Setups/publish.cer");
                    CertificateHelper.Install(cer);
                }
            }
            catch (Exception e)
            {
                Logger.Warning(e);
            }
        }

        if (Option.Current.IsCreateDesktopShortcut)
        {
            try
            {
                ShortcutHelper.CreateShortcutOnDesktop(Option.Current.DisplayName, Path.Combine(Option.Current.InstallLocation, Option.Current.ExeName));
            }
            catch (Exception e)
            {
                Logger.Warning(e);
            }
        }

        if (Option.Current.IsCreateAsAutoRun)
        {
            try
            {
                RegistyAutoRunHelper.Enable(Option.Current.KeyName, $"\"{Path.Combine(Option.Current.InstallLocation, Option.Current.ExeName)}\" {Option.Current.AutoRunLaunchCommand}");
            }
            catch (Exception e)
            {
                Logger.Warning(e);
            }
        }

        if (Option.Current.IsCreateQuickLaunch)
        {
            try
            {
                if (RuntimeHelper.IsElevated)
                {
                    ShortcutHelper.CreateShortcutOnQuickLaunch(Option.Current.DisplayName, Path.Combine(Option.Current.InstallLocation, Option.Current.ExeName));
                }
            }
            catch (Exception e)
            {
                Logger.Warning(e);
            }
        }

        if (Option.Current.IsPinToStartMenu)
        {
            try
            {
                if (RuntimeHelper.IsElevated)
                {
                    _ = StartMenuHelper.PinToStartMenu(Path.Combine(Option.Current.InstallLocation, Option.Current.ExeName));
                }
            }
            catch (Exception e)
            {
                Logger.Warning(e);
            }
        }

        if (Option.Current.IsCreateStartMenu)
        {
            try
            {
                if (RuntimeHelper.IsElevated)
                {
                    StartMenuHelper.CreateStartMenuFolder(Option.Current.DisplayName, Path.Combine(Option.Current.InstallLocation, Option.Current.ExeName), Option.Current.IsCreateUninst);
                }
            }
            catch (Exception e)
            {
                Logger.Warning(e);
            }
        }

        if (Option.Current.IsEnvironmentVariable)
        {
            try
            {
                AddEnvironmentVariable(Option.Current.InstallLocation);

                foreach (string directory in Directory.EnumerateDirectories(Option.Current.InstallLocation, "*", SearchOption.AllDirectories))
                {
                    if (new DirectoryInfo(directory).Name == "bin")
                    {
                        AddEnvironmentVariable(directory);
                    }
                }

                static void AddEnvironmentVariable(string directoryPath)
                {
                    if (RuntimeHelper.IsElevated)
                    {
                        EnvironmentVariableHelper.AddDirectoryToUserPath(directoryPath);
                        EnvironmentVariableHelper.AddDirectoryToSystemPath(directoryPath);
                    }
                    else
                    {
                        EnvironmentVariableHelper.AddDirectoryToUserPath(directoryPath);
                    }
                }
            }
            catch (Exception e)
            {
                Logger.Warning(e);
            }
        }

        try
        {
            StartMenuHelper.AddToRecent(Path.Combine(Option.Current.InstallLocation, Option.Current.ExeName));
        }
        catch (Exception e)
        {
            Logger.Warning(e);
        }
    }

    private static void ValidateUninstaller(Stream? uninstStream)
    {
        if (uninstStream == null || uninstStream.Length == 0)
        {
            throw new InstallFileException("Uninst.exe", "[Verify] Missing or empty uninstaller resource 'Uninst.exe'");
        }
    }

    public static void CreateUninst(Stream uninstStream)
    {
        if (!Option.Current.IsCreateUninst)
        {
            return;
        }

        ValidateUninstaller(uninstStream);
        string name = UninstallerName;
        string directory = Option.Current.InstallLocation;

        using (FileStream fileStream = new(Path.Combine(directory, name), FileMode.Create))
        {
            uninstStream.Seek(0, SeekOrigin.Begin);
            uninstStream.CopyTo(fileStream);
        }
        ArchiveFileHelper.VerifyFile(directory, name, uninstStream.Length);
    }
}

internal sealed class InstallFileLockedException(string fileName) : IOException($"[PrepareInstall] '{fileName}' is locked.")
{
    public string FileName { get; } = fileName;
}
