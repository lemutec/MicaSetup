using MicaSetup.Helper;
using System;
using System.Windows;

namespace MicaSetup;

public partial class App : Application, IApp
{
    private static readonly Uri MainWindowUri = new("Views/MainWindow.xaml", UriKind.Relative);

    public App()
    {
        InitializeComponent();

        if (Option.Current.IsCliUnattended)
        {
            // Do not assign StartupUri here. WPF rejects StartupUri = null, so quiet/passive
            // must start without a URI and only set one when a window should open.
            Startup += OnUnattendedStartup;
        }
        else
        {
            StartupUri = MainWindowUri;
        }
    }

    private async void OnUnattendedStartup(object sender, StartupEventArgs e)
    {
        if (Option.Current.CliUiMode == CliUiMode.Quiet)
        {
            // No window will ever be shown, so any missed shutdown leaves an invisible process behind.
            int exitCode = CliExitCode.Failure;
            try
            {
                exitCode = await SetupPipelineHelper.RunUnattendedAsync();
            }
            catch (Exception ex)
            {
                Logger.Fatal(ex);
            }
            SetupPipelineHelper.Exit(exitCode);
            return;
        }

        bool prepared;
        try
        {
#if SETUP
            prepared = SetupPipelineHelper.PrepareInstall();
#elif UNINST
            prepared = SetupPipelineHelper.PrepareUninstall();
#else
            prepared = true;
#endif
        }
        catch (Exception ex)
        {
            Logger.Fatal(ex);
            prepared = false;
        }

        if (!prepared)
        {
            SetupPipelineHelper.Exit(CliExitCode.Failure);
            return;
        }

        StartupUri = MainWindowUri;
    }
}

public interface IApp
{
    public int Run();
}
