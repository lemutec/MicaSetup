using MicaSetup.Helper;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Baml2006;
using System.Xaml;

namespace MicaSetup.Core;

public static class Locale
{
    /// <summary>
    /// https://learn.microsoft.com/en-us/typography/fonts/windows_11_font_list
    /// https://learn.microsoft.com/en-us/typography/fonts/windows_10_font_list
    /// https://learn.microsoft.com/en-us/typography/fonts/windows_81_font_list
    /// https://learn.microsoft.com/en-us/typography/fonts/windows_8_font_list
    /// https://learn.microsoft.com/en-us/typography/fonts/windows_7_font_list
    /// </summary>
    public static List<TrFont> FontSelector { get; } = [];

    public static event EventHandler? CultureChanged;

    /// <summary>
    /// Must match the English resource file name (<c>en.xaml</c>), not <c>en-US</c>.
    /// Using <c>en-US</c> fails dictionary promotion and leaves another packed language (e.g. Japanese) on top.
    /// </summary>
    public static CultureInfo Fallback { get; } = new CultureInfo("en");

    public static CultureInfo Culture
    {
        get => CultureInfo.CurrentUICulture;
        set => SetCulture(value);
    }

    private static void SetCulture(CultureInfo? value)
    {
        CultureInfo culture = Resolve(value);

        // Only merge the active language (plus en from App.xaml). Avoid merging every packed dictionary.
        EnsureLanguageDictionary(culture.Name);

        // Promote the resolved language dictionary to the end of MergedDictionaries (WPF last-wins).
        // If that fails, force English so unsupported UI cultures never keep a non-English pack on top.
        if (!TryPromoteLanguageDictionary(culture.Name))
        {
            _ = TryPromoteLanguageDictionary("en");
            if (!string.Equals(culture.Name, "en", StringComparison.OrdinalIgnoreCase))
            {
                culture = Fallback;
            }
        }

        CultureInfo.CurrentCulture
            = CultureInfo.CurrentUICulture
            = culture;

        CultureChanged?.Invoke(CultureChanged.Target, EventArgs.Empty);
    }

    private static bool TryPromoteLanguageDictionary(string name)
    {
        if (Application.Current == null || string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        try
        {
            string source = $"/Resources/Languages/{name}.xaml";

            foreach (ResourceDictionary dictionary in Application.Current.Resources.MergedDictionaries)
            {
                if (dictionary.Source != null && dictionary.Source.OriginalString.Equals(source, StringComparison.Ordinal))
                {
                    Application.Current.Resources.MergedDictionaries.Remove(dictionary);
                    Application.Current.Resources.MergedDictionaries.Add(dictionary);
                    return true;
                }
            }
        }
        catch (Exception e)
        {
            _ = e;
        }

        return false;
    }

    /// <summary>
    /// Merge all whitelisted language dictionaries (beyond the default en in App.xaml).
    /// Prefer <see cref="EnsureLanguageDictionary"/> when only the active culture is needed.
    /// </summary>
    public static void EnsureSupportLanguageDictionaries()
    {
        foreach (string name in GetEffectiveSupportLanguages())
        {
            EnsureLanguageDictionary(name);
        }
    }

    /// <summary>
    /// Merge a single language dictionary if packed and not already present.
    /// </summary>
    public static void EnsureLanguageDictionary(string name)
    {
        if (Application.Current == null
            || string.IsNullOrWhiteSpace(name)
            || string.Equals(name, "en", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string source = $"/Resources/Languages/{name}.xaml";

        foreach (ResourceDictionary dictionary in Application.Current.Resources.MergedDictionaries)
        {
            if (dictionary.Source != null && dictionary.Source.OriginalString.Equals(source, StringComparison.Ordinal))
            {
                return;
            }
        }

        if (!ResourceHelper.HasResource($"pack://application:,,,/MicaSetup;component/Resources/Languages/{name}.xaml"))
        {
            return;
        }

        try
        {
            Application.Current.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri(source, UriKind.Relative),
            });
        }
        catch (Exception e)
        {
            _ = e;
        }
    }

    public static IEnumerable<string> GetEffectiveSupportLanguages()
    {
        HashSet<string> set = new(StringComparer.OrdinalIgnoreCase) { "en" };
        string[]? configured = Option.Current.SupportLanguages;

        if (configured == null || configured.Length == 0)
        {
            return set;
        }

        foreach (string lang in configured)
        {
            if (!string.IsNullOrWhiteSpace(lang))
            {
                _ = set.Add(lang.Trim());
            }
        }

        return set;
    }

    public static bool IsSupportLanguage(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        if (string.Equals(name, "en", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        string[]? configured = Option.Current.SupportLanguages;

        // null/empty: any packed language resource is eligible (HasCulture still checks the file).
        if (configured == null || configured.Length == 0)
        {
            return true;
        }

        foreach (string lang in configured)
        {
            if (string.Equals(lang?.Trim(), name, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static CultureInfo Resolve(CultureInfo? value)
    {
        CultureInfo culture = value ?? Fallback;

        while (!HasCulture(culture))
        {
            if (culture.Parent == CultureInfo.InvariantCulture)
            {
                break;
            }

            culture = culture.Parent;
        }

        // Unsupported UI cultures (e.g. de-DE when only en/zh/ja are packed) must fall back to English.
        if (!HasCulture(culture))
        {
            culture = Fallback;
        }

        return culture;
    }

    public static bool HasCulture(CultureInfo culture)
        => culture != null
        && IsSupportLanguage(culture.Name)
        && ResourceHelper.HasResource($"pack://application:,,,/MicaSetup;component/Resources/Languages/{culture.Name}.xaml");
}

internal static class LocaleExtension
{
    public static string Tr(this string key)
    {
        try
        {
            if (Application.Current == null)
            {
                return TrBaml(key);
            }
            if (Application.Current!.FindResource(key) is string value)
            {
                return value;
            }
        }
        catch (Exception e)
        {
            _ = e;
        }
        return null!;

        static string TrBaml(string key)
        {
            try
            {
                using Stream resourceXaml = ResourceHelper.GetStream($"pack://application:,,,/MicaSetup;component/Resources/Languages/{Locale.Resolve(CultureInfo.CurrentUICulture).Name}.xaml");
                if (LoadBaml(resourceXaml) is ResourceDictionary resourceDictionary)
                {
                    return (resourceDictionary[key] as string)!;
                }
            }
            catch (Exception e)
            {
                _ = e;
            }
            return null!;
        }

        static object LoadBaml(Stream stream)
        {
            using Baml2006Reader reader = new(stream);
            using XamlObjectWriter writer = new(reader.SchemaContext);

            while (reader.Read())
            {
                writer.WriteNode(reader);
            }
            return writer.Result;
        }
    }

    public static string Tr(this string key, params object[] args)
    {
        return string.Format(Tr(key)?.ToString(), args);
    }
}

public class TrFont
{
    public string? Name { get; set; }
    public string? TwoName { get; set; }
    public string? ThreeName { get; set; }

    public string? ResourceFontFileName { get; set; }
    public string? ResourceFontFamilyName { get; set; }
    public string? ResourceFamilyName => !string.IsNullOrWhiteSpace(ResourceFontFileName) && !string.IsNullOrWhiteSpace(ResourceFontFamilyName) ? $"./{ResourceFontFileName}#{ResourceFontFamilyName}" : null!;

    public string? SystemFamilyName { get; set; }
    public string? SystemFamilyNameBackup { get; set; }
}

public static class TrFontExtension
{
    public static TrFont OnNameOf(this TrFont self, string name)
    {
        self.Name = name ?? throw new ArgumentNullException(nameof(name));
        self.TwoName = null!;
        self.ThreeName = null!;
        return self;
    }

    public static TrFont OnTwoNameOf(this TrFont self, string twoName)
    {
        self.Name = null!;
        self.TwoName = twoName ?? throw new ArgumentNullException(nameof(twoName));
        self.ThreeName = null!;
        return self;
    }

    public static TrFont OnThreeNameOf(this TrFont self, string threeName)
    {
        self.Name = null!;
        self.TwoName = null!;
        self.ThreeName = threeName ?? throw new ArgumentNullException(nameof(threeName));
        return self;
    }

    public static TrFont OnAnyName(this TrFont self)
    {
        self.Name = null!;
        self.TwoName = null!;
        self.ThreeName = null!;
        return self;
    }

    public static TrFont ForResourceFont(this TrFont self, string fontFileName, string familyName)
    {
        self.ResourceFontFileName = fontFileName ?? throw new ArgumentNullException(nameof(fontFileName));
        self.ResourceFontFamilyName = familyName ?? throw new ArgumentNullException(nameof(familyName));
        return self;
    }

    public static TrFont ForSystemFont(this TrFont self, string familyName, string familyNameBackup = null!)
    {
        self.SystemFamilyName = familyName ?? throw new ArgumentNullException(nameof(familyName));
        self.SystemFamilyNameBackup = familyNameBackup;
        _ = !new Regex("^[a-zA-Z ]+$").IsMatch(familyName) ? throw new ArgumentException(nameof(familyName)) : default(object);
        return self;
    }
}
