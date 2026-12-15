using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MDRG_Analyzer_Multi_Platform;

/// <summary>Reads and writes a save file. Contains no UI code.</summary>
public sealed class SaveDocument
{
    private JObject _root;
    private readonly bool _indented;

    public string FilePath { get; }
    public string Content { get; }

    private SaveDocument(string path, string content)
    {
        FilePath = path;
        Content = content;
        _indented = content.Contains('\n');
        _root = Parse(content);
    }

    public static SaveDocument Load(string path) => new(path, File.ReadAllText(path));

    // Keep date-like strings exactly as they are written in the file.
    private static JObject Parse(string json)
    {
        using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
        return JObject.Load(reader);
    }

    public int SlotCount => ((JArray)_root["saves"]!).Count;

    private JToken Slot(int index) => _root["saves"]![index]!;

    public JObject SaveData(int index) => Parse(Slot(index)["savedata"]!.ToString());

    public int SlotNumber(int index) => Slot(index).Value<int>("slot");
    public long IngameTime(int index) => Slot(index).Value<long>("ingameTime");
    public string Notes(int index) => Slot(index).Value<string>("notes") ?? "";

    public HashSet<string> Achievements => Strings(_root["achievements"]?["values"]);
    public HashSet<string> VisitedWebsites => Strings(_root["visitedWebsites"]);

    private static HashSet<string> Strings(JToken? array) =>
        array is JArray a ? a.Select(t => t.ToString()).ToHashSet() : new HashSet<string>();

    /// <summary>How a JSON value is shown in a text box.</summary>
    public static string Display(JToken? token) => token switch
    {
        null => "",
        { Type: JTokenType.Null } => "",
        { Type: JTokenType.String } => token.Value<string>()!,
        _ => token.ToString(Formatting.None)
    };

    // Converts edited text back to the type the value had, so numbers stay numbers.
    private static JToken Convert(string key, JToken old, string text)
    {
        var inv = CultureInfo.InvariantCulture;
        switch (old.Type)
        {
            case JTokenType.Integer when long.TryParse(text, NumberStyles.Integer, inv, out var i):
                return i;
            case JTokenType.Float when double.TryParse(text, NumberStyles.Float, inv, out var d):
                return d;
            case JTokenType.Boolean when bool.TryParse(text, out var b):
                return b;
            case JTokenType.String or JTokenType.Null:
                return text;
            case JTokenType.Object or JTokenType.Array:
                return JToken.Parse(text);
            default:
                throw new FormatException($"\"{text}\" is not a valid value for {key}.");
        }
    }

    public sealed record Edits(
        IReadOnlyDictionary<string, string> Values,
        bool LightSwitchOn,
        string Notes,
        IReadOnlyCollection<string> KnownAchievements,
        IReadOnlyCollection<string> CheckedAchievements,
        IReadOnlyCollection<string> KnownWebsites,
        IReadOnlyCollection<string> CheckedWebsites);

    /// <summary>Applies the edits to one slot and writes the file.</summary>
    public void Save(int index, Edits edits)
    {
        var root = (JObject)_root.DeepClone(); // nothing changes if anything fails
        var slot = root["saves"]![index]!;
        var data = Parse(slot["savedata"]!.ToString());
        string before = data.ToString(Formatting.None);

        foreach (var (key, text) in edits.Values)
        {
            var old = data[key];
            // Only write values that exist in this slot and were actually changed.
            if (old == null || Display(old).ReplaceLineEndings("\n") == text.ReplaceLineEndings("\n")) continue;
            data[key] = Convert(key, old, text);
        }

        if (edits.LightSwitchOn != (data.Value<bool?>("lightSwitchOn") ?? false))
            data["lightSwitchOn"] = edits.LightSwitchOn;

        if (data.ToString(Formatting.None) != before)
        {
            bool indented = slot["savedata"]!.ToString().Contains('\n');
            slot["savedata"] = data.ToString(indented ? Formatting.Indented : Formatting.None);
        }

        if (edits.Notes.ReplaceLineEndings("\n") != Notes(index).ReplaceLineEndings("\n"))
            slot["notes"] = edits.Notes;

        if (root["achievements"] is JObject achievements)
            achievements["values"] = Merge(achievements["values"], edits.KnownAchievements, edits.CheckedAchievements);
        root["visitedWebsites"] = Merge(root["visitedWebsites"], edits.KnownWebsites, edits.CheckedWebsites);

        string temp = FilePath + ".tmp";
        File.WriteAllText(temp, root.ToString(_indented ? Formatting.Indented : Formatting.None));
        File.Move(temp, FilePath, overwrite: true);
        _root = root;
    }

    // Entries this app has no checkbox for are kept, so newer game content is not lost.
    private static JArray Merge(JToken? existing, IReadOnlyCollection<string> known, IReadOnlyCollection<string> ticked)
    {
        var current = existing is JArray a ? a.Select(t => t.ToString()) : Enumerable.Empty<string>();
        return new JArray(current.Where(x => !known.Contains(x) || ticked.Contains(x))
                                 .Concat(ticked)
                                 .Distinct()
                                 .ToArray());
    }
}
