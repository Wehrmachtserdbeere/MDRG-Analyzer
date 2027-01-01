using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Avalonia.Media;
using Newtonsoft.Json;

namespace MDRG_Analyzer_Multi_Platform;

/// <summary>Same .mdrg_theme file format as the WinForms version.</summary>
public class AppTheme
{
    public string? NameEN { get; set; }
    public string? NameDE { get; set; }
    public string? NameZH { get; set; }
    public string? NameJA { get; set; }
    public string? NameES { get; set; }
    public string? NamePT { get; set; }
    public byte BGA { get; set; }
    public byte BGR { get; set; }
    public byte BGG { get; set; }
    public byte BGB { get; set; }
    public byte FGA { get; set; }
    public byte FGR { get; set; }
    public byte FGG { get; set; }
    public byte FGB { get; set; }

    [JsonIgnore] public Color Background => Color.FromArgb(BGA, BGR, BGG, BGB);
    [JsonIgnore] public Color Foreground => Color.FromArgb(FGA, FGR, FGG, FGB);

    public string LocalizedName(string language)
    {
        var name = language switch
        {
            "de" => NameDE, "zh" => NameZH, "ja" => NameJA, "es" => NameES, "pt" => NamePT, _ => NameEN
        };
        if (string.IsNullOrEmpty(name)) name = NameEN;
        return string.IsNullOrEmpty(name) ? "Unknown" : name;
    }

    public static List<AppTheme> LoadAll()
    {
        var themes = new List<AppTheme>();
        var directory = Path.Combine(AppContext.BaseDirectory, "themes");
        try
        {
            Directory.CreateDirectory(directory);
            var defaults = Path.Combine(directory, "Default.mdrg_theme");
            if (!File.Exists(defaults))
                File.WriteAllText(defaults, JsonConvert.SerializeObject(Defaults(), Formatting.Indented));

            foreach (var file in Directory.GetFiles(directory, "*.mdrg_theme"))
            {
                // One malformed file must not drop the themes that follow it.
                try
                {
                    themes.AddRange(JsonConvert.DeserializeObject<List<AppTheme>>(File.ReadAllText(file)) ?? new());
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Skipping malformed theme file {file}: {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error loading themes from {directory}: {ex.Message}");
            if (themes.Count == 0) themes.AddRange(Defaults()); // e.g. read-only install folder
        }
        return themes;
    }

    private static AppTheme Make(string en, string de, string zh, string ja, string es, string pt, byte bg, byte fg) => new()
    {
        NameEN = en, NameDE = de, NameZH = zh, NameJA = ja, NameES = es, NamePT = pt,
        BGA = 255, BGR = bg, BGG = bg, BGB = bg, FGA = 255, FGR = fg, FGG = fg, FGB = fg
    };

    private static List<AppTheme> Defaults() => new()
    {
        Make("Very Dark", "Sehr Dunkel", "非常暗的", "非常に暗い", "Muy Oscuro", "Muito Escuro", 0, 255),
        Make("Dark", "Dunkel", "黑暗", "ダーク", "Oscuro", "Escuro", 48, 220),
        Make("Pure Light", "Rein Hell", "纯亮", "ピュアライト", "Pura Luz", "Luz Pura", 255, 0),
        Make("Light", "Hell", "光亮", "ライト", "Claro", "Claro", 220, 48)
    };
}
