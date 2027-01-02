using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MDRG_Analyzer_Multi_Platform;

/// <summary>Why a file or slot was rejected, so the UI can pick the right localized message.</summary>
public enum InvalidSaveKind
{
    /// <summary>The file or slot lacks the expected structure.</summary>
    NotASaveFile,
    /// <summary>A slot's "savedata" is empty, which happens when the save was never exported.</summary>
    EmptySavedata,
    /// <summary>A slot's "savedata" is the literal string "null".</summary>
    NullSavedata,
    /// <summary>A slot's "savedata" exists but cannot be parsed as a JSON object.</summary>
    CorruptSavedata
}

/// <summary>Thrown when a file parses as JSON but is not a valid MDRG save file.</summary>
public sealed class InvalidSaveFileException : Exception
{
    public InvalidSaveKind Kind { get; }

    public InvalidSaveFileException(InvalidSaveKind kind, string message) : base(message)
    {
        Kind = kind;
    }
}

/// <summary>Reads and writes a save file. Contains no UI code.</summary>
public sealed class SaveDocument
{
    private JObject _root;
    private readonly bool _indented;

    public string FilePath { get; }

    private SaveDocument(string path, string content)
    {
        FilePath = path;
        _indented = content.Contains('\n');
        _root = Parse(content);
    }

    public static SaveDocument Load(string path) => new(path, File.ReadAllText(path));

    /// <summary>
    /// The document as JSON text, regenerated from the parsed DOM on demand.
    /// The raw file text is not retained, so only the DOM is kept in memory.
    /// </summary>
    public string ToJson() => _root.ToString(_indented ? Formatting.Indented : Formatting.None);

    // Keep date-like strings exactly as they are written in the file.
    private static JObject Parse(string json)
    {
        using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
        return JObject.Load(reader);
    }

    // Structural validation: a file that parses as JSON but lacks the expected shape
    // is reported as "not a valid MDRG save file" instead of throwing NullReferenceException.
    private static JArray ValidSaves(JObject root) => root["saves"] as JArray
        ?? throw new InvalidSaveFileException(InvalidSaveKind.NotASaveFile, "The file has no \"saves\" array.");

    private static JToken ValidSlot(JArray saves, int index)
    {
        if (index < 0 || index >= saves.Count)
            throw new ArgumentOutOfRangeException(nameof(index), index, "Save slot index is out of range.");
        return saves[index];
    }

    private static JObject ValidSlotData(JToken slot, int index)
    {
        var raw = slot["savedata"];
        if (raw == null || raw.Type == JTokenType.Null)
            throw new InvalidSaveFileException(InvalidSaveKind.NotASaveFile, $"Save slot {index + 1} has no \"savedata\" field.");
        var text = raw.ToString();
        if (string.IsNullOrWhiteSpace(text))
            throw new InvalidSaveFileException(InvalidSaveKind.EmptySavedata, $"Save slot {index + 1} has empty save data.");
        if (string.Equals(text.Trim(), "null", StringComparison.OrdinalIgnoreCase))
            throw new InvalidSaveFileException(InvalidSaveKind.NullSavedata, $"Save slot {index + 1} has \"null\" save data.");
        try
        {
            return Parse(text);
        }
        catch (JsonException ex)
        {
            // The slot's savedata is not a JSON object (truncated, corrupt, or the literal "null").
            throw new InvalidSaveFileException(InvalidSaveKind.CorruptSavedata, $"Save slot {index + 1} has unreadable save data: {ex.Message}");
        }
    }

    public int SlotCount => ValidSaves(_root).Count;

    private JToken Slot(int index) => ValidSlot(ValidSaves(_root), index);

    public JObject SaveData(int index) => ValidSlotData(Slot(index), index);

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

    /// <summary>
    /// Reads a boolean from JSON. Tolerates unexpected types (string, number, null, missing)
    /// by interpreting them sensibly instead of throwing, so one odd value can't break the
    /// whole load or save.
    /// </summary>
    public static bool ReadBool(JToken? token) => token switch
    {
        null or { Type: JTokenType.Null } => false,
        { Type: JTokenType.Boolean } b => b.Value<bool>(),
        { Type: JTokenType.String } s => TryParseBool(s.Value<string>()!, out var parsed) && parsed,
        { Type: JTokenType.Integer } i => i.Value<long>() != 0,
        { Type: JTokenType.Float } f => f.Value<double>() != 0,
        _ => false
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
            case JTokenType.Boolean when TryParseBool(text, out var b):
                return b;
            case JTokenType.String or JTokenType.Null:
                return text;
            case JTokenType.Object or JTokenType.Array:
                return JToken.Parse(text);
            default:
                throw new FormatException($"\"{text}\" is not a valid value for {key}.");
        }
    }

    // Picks a JSON type for a key the slot does not have yet, so numbers stay numbers.
    private static JToken Infer(string key, string text)
    {
        var inv = CultureInfo.InvariantCulture;
        if (long.TryParse(text, NumberStyles.Integer, inv, out var i)) return i;
        if (double.TryParse(text, NumberStyles.Float, inv, out var d)) return d;
        if (TryParseBool(text, out var b)) return b;
        return text;
    }

    // Parses booleans explicitly invariant, so round-tripping with Display
    // (which renders True/False) never depends on the current culture.
    private static bool TryParseBool(string text, out bool value)
    {
        if (string.Equals(text, "True", StringComparison.OrdinalIgnoreCase)) { value = true; return true; }
        if (string.Equals(text, "False", StringComparison.OrdinalIgnoreCase)) { value = false; return true; }
        value = false;
        return false;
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
        var slot = ValidSlot(ValidSaves(root), index);
        var data = ValidSlotData(slot, index);
        string before = data.ToString(Formatting.None);

        foreach (var (key, text) in edits.Values)
        {
            var old = data[key];
            if (old == null)
            {
                // The slot lacks this key. Add it so the user's edit is not silently
                // discarded; empty text means there is nothing to write.
                if (text.ReplaceLineEndings("\n") == "") continue;
                data[key] = Infer(key, text);
                continue;
            }
            // Only write values that were actually changed.
            if (Display(old).ReplaceLineEndings("\n") == text.ReplaceLineEndings("\n")) continue;
            data[key] = Convert(key, old, text);
        }

        if (edits.LightSwitchOn != ReadBool(data["lightSwitchOn"]))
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

        // Only touch visitedWebsites when the merge actually changes it, so a save with no
        // website edits doesn't gain an empty array the game never wrote.
        var websites = Merge(root["visitedWebsites"], edits.KnownWebsites, edits.CheckedWebsites);
        if (root["visitedWebsites"] != null || websites.Count > 0)
            root["visitedWebsites"] = websites;

        // Nothing changed: leave the file (and its mtime/hash) untouched.
        if (JToken.DeepEquals(root, _root)) return;

        string temp = FilePath + ".tmp";
        try
        {
            File.WriteAllText(temp, root.ToString(_indented ? Formatting.Indented : Formatting.None));
            File.Move(temp, FilePath, overwrite: true);
        }
        catch
        {
            // Clean up the temp file (partial write or failed move) before rethrowing.
            try { File.Delete(temp); } catch { /* best-effort cleanup */ }
            throw;
        }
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
