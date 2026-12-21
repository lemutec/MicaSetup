using MicaSetup.Design.ComponentModel;
using MicaSetup.Design.Controls;
using MicaSetup.Helper;
using MicaSetup.Services;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;

namespace MicaSetup.ViewModels;

#pragma warning disable CS0162

public partial class InstallViewModel : ObservableObject
{
    public string Message => Option.Current.MessageOfPage2;

    [ObservableProperty]
    private string installInfo = string.Empty;

    [ObservableProperty]
    private double installProgress = 0d;

    public InstallViewModel()
    {
        Option.Current.Installing = true;
        InstallInfo = "Preparing".Tr();

        _ = Task.Run(async () =>
        {
            await Task.Delay(200).ConfigureAwait(true);

            InstallInfo = "ProgressTipsInstalling".Tr();
            bool success = SetupPipelineHelper.Install(out Exception? error, (progress, key) =>
            {
                ApplicationDispatcherHelper.BeginInvoke(() =>
                {
                    if (!Option.Current.Installing)
                    {
                        return;
                    }
                    // Reserve completion for the verified installation, including the uninstaller.
                    InstallProgress = progress * 99d;
                    InstallInfo = key;
                });
            });

            if (!success)
            {
                Option.Current.Installing = false;
                ApplicationDispatcherHelper.Invoke(() => ShowFailure(error!));
                return;
            }

            if (false)
            {
                try
                {
                    IDotNetVersionService dotNetService = ServiceManager.GetService<IDotNetVersionService>();
                    DotNetInstallInfo info = dotNetService.GetInfo(new Version(4, 8));

                    try
                    {
                        if (dotNetService.GetNetFrameworkVersion() < info.Version)
                        {
                            InstallInfo = $"{"Preparing".Tr()} {info.Name}";
                            if (!dotNetService.InstallNetFramework(info.Version, (t, e) =>
                            {
                                ApplicationDispatcherHelper.BeginInvoke(() =>
                                {
                                    InstallInfo = $"{t switch { ProgressType.Download => "Downloading".Tr(), _ or ProgressType.Install => "Installing".Tr() }} {info.Name}";
                                    InstallProgress = e.ProgressPercentage;
                                });
                            }))
                            {
                                ApplicationDispatcherHelper.BeginInvoke(() =>
                                {
                                    _ = MessageBox.Info(null!, "ComponentInstallFailedTips".Tr(info.Name));
                                    _ = FluentProcess.Start("explorer.exe", info.ThankYouUrl);
                                });
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        Logger.Error(e);
                        ApplicationDispatcherHelper.BeginInvoke(() =>
                        {
                            _ = MessageBox.Info(null!, "ComponentInstallFailedTips".Tr(info.Name) + Environment.NewLine + e.Message);
                            _ = FluentProcess.Start("explorer.exe", info.ThankYouUrl);
                        });
                    }
                }
                catch (Exception e)
                {
                    Logger.Error(e);
                }
            }

            ApplicationDispatcherHelper.Invoke(() =>
            {
                Option.Current.Installing = false;
                InstallProgress = 100d;
                InstallInfo = "InstallFinishTips".Tr();
            });
            await Task.Delay(200).ConfigureAwait(false);

            SetupPipelineHelper.RefreshExplorer();

            if (Option.Current.CliUiMode == CliUiMode.Passive)
            {
                int exitCode = SetupPipelineHelper.Complete(success);
                ApplicationDispatcherHelper.Invoke(() => SetupPipelineHelper.Exit(exitCode));
            }
            else
            {
                ApplicationDispatcherHelper.Invoke(Routing.GoToNext);
            }
        });
    }

    internal static void ShowFailure(Exception error)
    {
        try
        {
            if (Option.Current.CliUiMode == CliUiMode.Full)
            {
                string details = error.GetBaseException().Message;
                if (error is InstallFileLockedException locked)
                {
                    details = "LockedTipsAndExitTry".Tr(locked.FileName);
                }
                else if (error is InstallFileException fileError)
                {
                    if (fileError.InnerException == null)
                    {
                        details = "FileVerificationFailedTips".Tr();
                    }
                    if (details.IndexOf(fileError.FileName.Replace('/', '\\'), StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        details = fileError.FileName + Environment.NewLine + details;
                    }
                }
                _ = MessageBox.Info(ApplicationDispatcherHelper.MainWindow, "InstallFailedTips".Tr() + Environment.NewLine + details);
            }
        }
        finally
        {
            SetupPipelineHelper.Exit(CliExitCode.Failure);
        }
    }
}

partial class InstallViewModel
{
    public string InstallInfo
    {
        get => installInfo;
        set
        {
            if (!EqualityComparer<string>.Default.Equals(installInfo, value))
            {
                OnInstallInfoChanging(value);
                OnInstallInfoChanging(default, value);
                OnPropertyChanging(new PropertyChangingEventArgs("InstallInfo"));
                installInfo = value;
                OnInstallInfoChanged(value);
                OnInstallInfoChanged(default, value);
                OnPropertyChanged(new PropertyChangedEventArgs("InstallInfo"));
            }
        }
    }

    public double InstallProgress
    {
        get => installProgress;
        set
        {
            if (!EqualityComparer<double>.Default.Equals(installProgress, value))
            {
                OnInstallProgressChanging(value);
                OnInstallProgressChanging(default, value);
                OnPropertyChanging(new PropertyChangingEventArgs("InstallProgress"));
                installProgress = value;
                OnInstallProgressChanged(value);
                OnInstallProgressChanged(default, value);
                OnPropertyChanged(new PropertyChangedEventArgs("InstallProgress"));
            }
        }
    }

    partial void OnInstallInfoChanging(string value);

    partial void OnInstallInfoChanging(string? oldValue, string newValue);

    partial void OnInstallInfoChanged(string value);

    partial void OnInstallInfoChanged(string? oldValue, string newValue);

    partial void OnInstallProgressChanging(double value);

    partial void OnInstallProgressChanging(double oldValue, double newValue);

    partial void OnInstallProgressChanged(double value);

    partial void OnInstallProgressChanged(double oldValue, double newValue);
}
