using MicaSetup.Helper;
using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using DebugOut = System.Diagnostics.Debug;

namespace MicaSetup.Core;

public static class Logger
{
    private static readonly Lazy<TextWriterTraceListener> LogFile = new(CreateListener);

    private static TextWriterTraceListener CreateListener()
    {
        string folder = SpecialPathHelper.GetFolder();
        Directory.CreateDirectory(folder);
        string logFilePath = Path.Combine(folder, DateTime.Now.ToString(@"yyyyMMdd", CultureInfo.InvariantCulture) + ".log");
        TextWriterTraceListener listener = new(logFilePath);
#if LEGACY
        Trace.AutoFlush = true;
        Trace.Listeners.Clear();
        Trace.Listeners.Add(listener);
#endif
        return listener;
    }

    [SuppressMessage("Style", "IDE0060:")]
    public static void Ignore(params object[] values)
    {
    }

    [Conditional("DEBUG")]
    public static void Debug(params object[] values)
    {
        Log("DEBUG", string.Join(" ", values));
    }

    public static void Information(params object[] values)
    {
        Log("INFO", string.Join(" ", values));
    }

    public static void Warning(params object[] values)
    {
        Log("WARN", string.Join(" ", values));
    }

    public static void Error(params object[] values)
    {
        Log("ERROR", string.Join(" ", values));
    }

    public static void Fatal(params object[] values)
    {
        Log("FATAL", string.Join(" ", values));
    }

    public static void Exception(Exception e, string message = null!)
    {
        Log("ERROR", string.IsNullOrEmpty(message) ? e.ToString() : message + Environment.NewLine + e);
#if DEBUG
        Debugger.Break();
#endif
    }

    private static void Log(string type, string message)
    {
        StringBuilder sb = new();

        sb.Append(type + "|" + DateTime.Now.ToString(@"yyyy-MM-dd|HH:mm:ss.fff", CultureInfo.InvariantCulture))
          .Append("|" + GetCallerInfo())
          .Append("|" + message);

        DebugOut.WriteLine(sb.ToString());
        if (Option.Current.Logging)
        {
            try
            {
                LogFile.Value.WriteLine(sb.ToString());
                LogFile.Value.Flush();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // A full disk must not hide the original installation error.
                DebugOut.WriteLine(e);
            }
        }
    }

    private static string GetCallerInfo()
    {
        StackTrace stackTrace = new();

        MethodBase methodName = stackTrace.GetFrame(3)?.GetMethod()!;
        string? className = methodName?.DeclaringType?.Name;
        return className + "|" + methodName?.Name;
    }
}
