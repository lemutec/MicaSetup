using MicaSetup.Attributes;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace MicaSetup.Helper;

public static class RuntimeHelper
{
    public static bool IsElevated { get; } = GetElevated();
    public static bool IsDebuggerAttached => Debugger.IsAttached;
    public static bool IsDesignMode { get; } = GetDesignMode();

    private static Win32Exception? elevationFailureException;

    private static bool GetElevated()
    {
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        WindowsPrincipal principal = new(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }

    private static bool GetDesignMode()
    {
        if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
        {
            return true;
        }
        else if (Process.GetCurrentProcess().ProcessName == "devenv")
        {
            return true;
        }
        return false;
    }

    public static void EnsureElevated()
    {
        if (IsDebuggerAttached)
        {
            Logger.Warning("[RuntimeHelper] IsDebuggerAttached causes skip EnsureElevated");
            return;
        }
        if (elevationFailureException != null)
        {
            return;
        }
        if (!IsElevated)
        {
            Restart();
        }
    }

    public static void EnsureElevationFallbackAllowed()
    {
        if (elevationFailureException != null && !Option.Current.IsAllowElevationFallback)
        {
            Logger.Error(elevationFailureException);
            TempPathForkHelper.Clean();
            Environment.Exit(GetElevationFailureExitCode(elevationFailureException.NativeErrorCode));
        }
    }

    private static int GetElevationFailureExitCode(int nativeErrorCode)
        => nativeErrorCode == ErrorCancelled ? CliExitCode.UserCancel : CliExitCode.Failure;

    public static string ReArguments()
    {
        string[] args = Environment.GetCommandLineArgs().Skip(1).ToArray();

        for (int i = default; i < args.Length; i++)
        {
            args[i] = EscapeArgument(args[i]);
        }
        return string.Join(" ", args);
    }

    /// <summary>
    /// Quote an argument the same way <see cref="System.Diagnostics.Process"/> expects,
    /// including trailing backslashes and embedded quotes.
    /// </summary>
    public static string EscapeArgument(string argument)
    {
        argument ??= string.Empty;

        if (argument.Length > 0
            && argument.IndexOfAny([' ', '\t', '\n', '\v', '"']) < 0)
        {
            return argument;
        }

        StringBuilder builder = new();
        _ = builder.Append('"');

        for (int i = 0; ;)
        {
            int numBackSlashes = 0;
            while (i < argument.Length && argument[i] == '\\')
            {
                numBackSlashes++;
                i++;
            }

            if (i == argument.Length)
            {
                _ = builder.Append('\\', numBackSlashes * 2);
                break;
            }

            if (argument[i] == '"')
            {
                _ = builder.Append('\\', numBackSlashes * 2 + 1);
                _ = builder.Append('"');
            }
            else
            {
                _ = builder.Append('\\', numBackSlashes);
                _ = builder.Append(argument[i]);
            }
            i++;
        }

        _ = builder.Append('"');
        return builder.ToString();
    }

    public static void Restart(string fileName = null!, string dir = null!, string args = null!, int? exitCode = null, bool forced = false)
    {
        // Unattended CLI callers wait on this process, so it must stay alive and forward the child's exit code.
        bool waitForExit = CliParser.IsUnattended;
        bool isRequestElevation = RequestExecutionLevelAttribute.IsRequestAdmin && !IsElevated;
        FluentProcess process;

        try
        {
            if (waitForExit)
            {
                ReleaseSingleInstance();
            }

            process = FluentProcess.Create()
                .FileName(fileName ?? Path.Combine(dir ?? AppDomain.CurrentDomain.BaseDirectory, AppDomain.CurrentDomain.FriendlyName))
                .Arguments(args ?? ReArguments())
                .WorkingDirectory(dir ?? Environment.CurrentDirectory)
                .UseShellExecute()
                .Verb(RequestExecutionLevelAttribute.IsRequestAdmin ? "runas" : string.Empty)
                .Start();
        }
        catch (Win32Exception e)
        {
            // The child was never started (such as UAC cancelled), so the forked copy is not locked and can be removed now.
            if (fileName != null)
            {
                try
                {
                    File.Delete(fileName);
                    string? forkedDir = Path.GetDirectoryName(fileName);
                    if (forkedDir != null && Directory.Exists(forkedDir) && Directory.GetFileSystemEntries(forkedDir).Length == 0)
                    {
                        Directory.Delete(forkedDir);
                    }
                }
                catch
                {
                }
            }

            if (isRequestElevation)
            {
                elevationFailureException = e;
            }

            // Unattended callers already released the single-instance handle.
            // Disallowing elevation fallback must not continue unelevated either.
            if (waitForExit || (isRequestElevation && !Option.Current.IsAllowElevationFallback))
            {
                Logger.Error(e);
                TempPathForkHelper.Clean();
                Environment.Exit(GetElevationFailureExitCode(e.NativeErrorCode));
            }
            return;
        }
        if (waitForExit)
        {
            process.WaitForExit();
            Environment.Exit(process.ExitCode);
        }
        if (forced)
        {
            Process.GetCurrentProcess().Kill();
        }
        Environment.Exit(exitCode ?? 'r' + 'u' + 'n' + 'a' + 's');
    }

    private const int ErrorCancelled = 1223;

    private static EventWaitHandle? singleInstanceHandle;
    private static Task? singleInstanceTask;
    private static volatile bool singleInstanceReleased;

    public static void CheckSingleInstance(string instanceName, Action<bool> callback = null!)
    {
        EventWaitHandle? handle;

        try
        {
            handle = EventWaitHandle.OpenExisting(instanceName);
            handle.Set();
            callback?.Invoke(false);
            Environment.Exit(CliParser.IsUnattended ? CliExitCode.AlreadyRunning : 0xFFFF);
        }
        catch (WaitHandleCannotBeOpenedException)
        {
            callback?.Invoke(true);
            handle = new EventWaitHandle(false, EventResetMode.AutoReset, instanceName);
        }
        singleInstanceHandle = handle;
        singleInstanceTask = Task.Run(() =>
        {
            while (handle.WaitOne() && !singleInstanceReleased)
            {
                // Skip activation when there is no UI, such as quiet mode.
                if (Option.Current.CliUiMode == CliUiMode.Quiet)
                {
                    continue;
                }
                ApplicationDispatcherHelper.BeginInvoke(main =>
                {
                    main?.Activate();
                    main?.Show();
                });
            }
        });
    }

    /// <summary>
    /// Close the single instance handle so that a restarted child process can own it.
    /// </summary>
    public static void ReleaseSingleInstance()
    {
        if (singleInstanceHandle == null)
        {
            return;
        }

        singleInstanceReleased = true;
        _ = singleInstanceHandle.Set();
        _ = singleInstanceTask?.Wait(1000);
        singleInstanceHandle.Dispose();
        singleInstanceHandle = null;
    }
}
