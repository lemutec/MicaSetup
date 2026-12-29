using System;

namespace MakeIcon;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (AppDomain.CurrentDomain.IsDefaultAppDomain())
        {
            return EmbeddedConfiguration.Execute(args);
        }

        App.Main();
        return Environment.ExitCode;
    }
}
