using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace MDRG_Analyzer_Multi_Platform;

/// <summary>Reads the text out of the original .resx files in Assets/Lang.</summary>
public static class Loc
{
    private static Dictionary<string, string> _form = new();
    private static Dictionary<string, string> _strings = new();

    public static string Language { get; private set; } = "en";

    public static void Load(string culture)
    {
        Language = culture.Split('-')[0];
        _form = Read("Form1", culture);
        _strings = Read("Strings", culture);
    }

    /// <summary>A message from Strings.resx, or the key itself if it is missing.</summary>
    public static string S(string key) => _strings.GetValueOrDefault(key, key);

    /// <summary>A form text such as "saveButton.Text", or null.</summary>
    public static string? Form(string key) => _form.GetValueOrDefault(key);

    private static Dictionary<string, string> Read(string name, string culture)
    {
        var result = new Dictionary<string, string>();
        var names = new List<string> { name, $"{name}.{culture.Split('-')[0]}", $"{name}.{culture}" };

        foreach (var file in names.Distinct())
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Assets", "Lang", file + ".resx");
            if (!File.Exists(path)) continue;

            foreach (var data in XDocument.Load(path).Root!.Elements("data"))
            {
                // Skip images, sizes and other non-text entries.
                if (data.Attribute("type") != null || data.Attribute("mimetype") != null) continue;
                result[(string)data.Attribute("name")!] = (string?)data.Element("value") ?? "";
            }
        }
        return result;
    }
}
