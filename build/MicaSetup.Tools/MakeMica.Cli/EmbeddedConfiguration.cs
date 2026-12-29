using System;
using System.IO;
using System.Reflection;
using System.Xml.Linq;

namespace MakeMica.Cli;

internal static class EmbeddedConfiguration
{
    public static int Execute(params string[] args)
    {
        AppDomain current = AppDomain.CurrentDomain;
        Assembly executable = Assembly.GetExecutingAssembly();
        AppDomainSetup setup = new()
        {
            ApplicationBase = current.BaseDirectory,
            TargetFrameworkName = current.SetupInformation.TargetFrameworkName,
            // ConfigurationManager reads a file even when binding uses the embedded bytes.
            ConfigurationFile = Path.GetRandomFileName(),
        };
        setup.SetConfigurationBytes(GetConfiguration(executable));

        // ExecuteAssembly uses LoadFrom, which rejects executables marked as Internet downloads.
        AppDomain domain = AppDomain.CreateDomain(current.FriendlyName, null, setup);
        return domain.ExecuteAssemblyByName(executable.FullName, args);
    }

    private static byte[] GetConfiguration(Assembly executable)
    {
        using Stream config = executable.GetManifestResourceStream("MicaSetup.App.config")
            ?? throw new InvalidOperationException("Missing embedded application configuration.");
        XElement root = XElement.Load(config);
        if (root.Element("runtime") is not XElement runtime)
        {
            runtime = new XElement("runtime");
            root.Add(runtime);
        }

        // Bind the entry assembly to this exact file even when the published EXE was renamed.
        AssemblyName name = executable.GetName();
        byte[] token = name.GetPublicKeyToken();
        string publicKeyToken = token.Length == 0 ? "null" : BitConverter.ToString(token).Replace("-", "").ToLowerInvariant();
        // Fusion decodes file URLs and does not expand XML entities in codeBase paths.
        string href = executable.CodeBase.Replace("%", "%25").Replace("&", "%26");
        XNamespace ns = "urn:schemas-microsoft-com:asm.v1";
        runtime.Add(new XElement(ns + "assemblyBinding",
            new XElement(ns + "dependentAssembly",
                new XElement(ns + "assemblyIdentity",
                    new XAttribute("name", name.Name),
                    new XAttribute("publicKeyToken", publicKeyToken),
                    new XAttribute("culture", "neutral")),
                new XElement(ns + "codeBase",
                    new XAttribute("version", name.Version),
                    new XAttribute("href", href)))));

        using MemoryStream bytes = new();
        root.Save(bytes);
        return bytes.ToArray();
    }
}
