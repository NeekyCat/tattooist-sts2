using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

internal static class LocalizationChecks
{
    public static readonly Dictionary<string,string> Cultures = new()
    {
        ["jpn"] = "ja-JP", ["zhs"] = "zh-CN", ["kor"] = "ko-KR", ["eng"] = "en-US"
    };

    public static Dictionary<string,string> Read(string lang, string table) =>
        JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText($"Scar/localization/{lang}/{table}.json"))!;

    static (string Strike, string Defend) StarterTitles(string lang) => lang switch
    {
        "jpn" => ("ストライク", "防御"),
        "eng" => ("Strike", "Defend"),
        "zhs" => ("打击", "防御"),
        "kor" => ("타격", "수비"),
        _ => throw new ArgumentOutOfRangeException(nameof(lang))
    };

    static string Normalize(string s) =>
        Regex.Replace(s.Normalize(NormalizationForm.FormKC), @"\s|\p{P}|\p{Cf}", "").ToUpperInvariant();

    static HashSet<string> Variables(string s) =>
        Regex.Matches(s, @"\{(\w+)(?=[:}])").Select(m => m.Groups[1].Value).ToHashSet();

    public static void Validate(string? gamePack)
    {
        string[] tables = ["cards", "enchantments", "powers", "relics", "characters", "ancients", "rest_site_ui", "potions"];
        var baseline = tables.ToDictionary(t => t, t => Read("jpn", t));
        var native = gamePack == null ? null : ReadGameTitles(gamePack);
        foreach (var lang in Cultures.Keys)
        {
            var local = tables.ToDictionary(t => t, t => Read(lang, t));
            foreach (var (table, entries) in local)
            {
                if (!baseline[table].Keys.ToHashSet().SetEquals(entries.Keys))
                    throw new Exception($"{lang}/{table}: localization keys differ");
                foreach (var (key, value) in entries)
                {
                    if (string.IsNullOrWhiteSpace(value) || !Variables(baseline[table][key]).SetEquals(Variables(value)))
                        throw new Exception($"{lang}/{table}/{key}: empty or mismatched variables");
                    if (Regex.IsMatch(Regex.Replace(value, @"\[(gold|purple|blue|red)\][^\[]*\[/\1\]", ""), @"[\[\]]"))
                        throw new Exception($"{lang}/{table}/{key}: unexpected markup");
                }
            }

            var relicTitles = local["relics"].Keys.Where(k=>k.EndsWith(".title")).ToHashSet();
            if (!relicTitles.SetEquals(["SCAR-STARLIT_NIB.title", "SCAR-CELESTIAL_NIB.title",
                    "SCAR-ECHO_PRISM.title", "SCAR-POCKET_ATELIER.title"]) ||
                local["relics"].Keys.Any(k=>k.StartsWith("SCAR-INK_HOURGLASS.")))
                throw new Exception($"{lang}: relic localization does not match the four active relics");
            foreach (var text in new[]{local["relics"]["SCAR-POCKET_ATELIER.description"],
                         local["rest_site_ui"]["OPTION_SCAR_ETCH.description"]})
                if (!text.Contains('3') || !text.Contains('1') || Regex.IsMatch(text, "この戦闘中|this combat|本场战斗|이번 전투"))
                    throw new Exception($"{lang}: Etch must offer one of three permanent enchantments");
            // Exhaust is displayed by the game's keyword system on Burn Order itself.
            string order = local["cards"]["SCAR-BURNING_CHARM.description"];
            if (Regex.IsMatch(order, "廃棄|Exhaust|消耗|소멸") || !order.Contains("{Ink:diff()}"))
                throw new Exception($"{lang}: Burn Order should describe only the Swift enchantment");

            // Only the two standard starters must share names with the base game.
            // Keep both in the same uniqueness check as all other Scar titles.
            var (strike, defend) = StarterTitles(lang);
            if (local["cards"]["SCAR-NEEDLE_STRIKE.title"] != strike || local["cards"]["SCAR-DEFEND.title"] != defend)
                throw new Exception($"{lang}: starter titles must be '{strike}' and '{defend}'");
            var names = new Dictionary<string,string>();
            foreach (var table in new[]{"cards", "enchantments"})
            foreach (var (key, title) in local[table].Where(kv => kv.Key.EndsWith(".title")))
            {
                string normal = Normalize(title);
                if (normal.Length == 0 || !names.TryAdd(normal, key))
                    throw new Exception($"{lang}: '{title}' is empty or repeated at {key} and {names.GetValueOrDefault(normal)}");
                if (table == "cards" && key is "SCAR-NEEDLE_STRIKE.title" or "SCAR-DEFEND.title") continue;
                if (native != null && native[lang].TryGetValue(normal, out var conflict))
                    throw new Exception($"{lang}: '{title}' at {key} conflicts with base game {conflict}");
                if (table != "enchantments") continue;
                string source = key[5..^"_RUNE.title".Length] switch
                {
                    "POLLUTION" => "RIFT_SCRIPT", "GRACE" => "DEXTER_SCRIPT", "REVERSE" => "BACKSTROKE", "KINTSUGI" => "GILDED_GUARD",
                    var id => id + "_SCRIPT"
                };
                if (!local["cards"][$"SCAR-{source}.description"].Contains("]" + title + "[/"))
                    throw new Exception($"{lang}: {source} does not name {title}");
            }
            if (names.Count != 95) throw new Exception($"{lang}: expected 82 cards and 13 enchantments");
            if (local["cards"]["SCAR-RIFT_SCRIPT.description"].Contains("{Ink") ||
                local["enchantments"].Keys.Any(k => k.StartsWith("SCAR-RIFT_RUNE.") || k.StartsWith("SCAR-DUSK_RUNE.")))
                throw new Exception($"{lang}: retired Ink Blot effects");
            foreach (var (key, title) in local["powers"].Where(kv => kv.Key.EndsWith("_POWER.title")))
            {
                if (key is "SCAR-COLLAPSE_POWER.title" or "SCAR-FORBIDDEN_CURSE_POWER.title")
                {
                    if (!local["powers"].ContainsKey(key.Replace(".title", ".smartDescription")))
                        throw new Exception($"{lang}: missing smart description for {key}");
                    continue;
                }
                string card = key.Replace("_POWER.title", ".title").Replace("SCAR-ECHO.", "SCAR-TWIN_KOI.");
                if (local["cards"][card] != title) throw new Exception($"{lang}: inconsistent name for {key}");
            }
            Console.WriteLine($"PASS {lang}: starters {strike}/{defend}, {local.Values.Sum(t => t.Count)} strings, {names.Count} unique titles" +
                (native == null ? "" : $", checked against {native[lang].Count} distinct base game titles"));
        }
    }

    // Compare card and rune names and Vantom's moves with the installed game.
    // The index offsets are relative to the file data base. Nothing is exported.
    static Dictionary<string,Dictionary<string,string>> ReadGameTitles(string path)
    {
        using var file = File.OpenRead(path);
        using var reader = new BinaryReader(file);
        if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "GDPC" || reader.ReadUInt32() != 3)
            throw new InvalidDataException($"Expected a Godot v3 pack: {path}");
        file.Position = 24;
        long dataBase = reader.ReadInt64();
        file.Position = reader.ReadInt64();
        int count = reader.ReadInt32();
        var files = new Dictionary<string,(long offset, int size)>();
        for (int i = 0; i < count; i++)
        {
            string name = Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadInt32())).TrimEnd('\0');
            var offset = reader.ReadInt64();
            var size = reader.ReadInt64();
            file.Position += 20; // digest and flags
            if (name.StartsWith("localization/")) files[name] = (dataBase + offset, checked((int)size));
        }
        var result = Cultures.Keys.ToDictionary(lang => lang, _ => new Dictionary<string,string>());
        foreach (var lang in Cultures.Keys)
        foreach (var table in new[]{"cards","enchantments","monsters"})
        {
            var (offset, size) = files[$"localization/{lang}/{table}.json"];
            file.Position = offset;
            using var doc = JsonDocument.Parse(reader.ReadBytes(size));
            if (table == "monsters")
            {
                var cards = Read(lang, "cards");
                if (cards["SCAR-INK_SPEAR.title"] != doc.RootElement.GetProperty("VANTOM.moves.INKY_LANCE.title").GetString() ||
                    cards["SCAR-RIFT_SCRIPT.title"] != doc.RootElement.GetProperty("VANTOM.moves.INK_BLOT.title").GetString())
                    throw new Exception($"{lang}: Vantom move names differ");
                continue;
            }
            if (table == "enchantments" && !Read(lang, "cards")["SCAR-RIFT_SCRIPT.description"]
                .Contains("[purple]" + doc.RootElement.GetProperty("INKY.title").GetString() + "[/purple]"))
                throw new Exception($"{lang}: missing native Inky enchantment");
            if (table == "cards")
            {
                var (strike, defend) = StarterTitles(lang);
                foreach (var hero in new[] { "IRONCLAD", "SILENT", "REGENT", "NECROBINDER", "DEFECT" })
                    if (doc.RootElement.GetProperty($"STRIKE_{hero}.title").GetString() != strike ||
                        doc.RootElement.GetProperty($"DEFEND_{hero}.title").GetString() != defend)
                        throw new Exception($"{lang}: starter titles differ from {hero}");
            }
            var titles = doc.RootElement.EnumerateObject().Where(p => p.Name.EndsWith(".title")).ToArray();
            if (titles.Length == 0) throw new InvalidDataException($"No titles for {lang}/{table}");
            foreach (var p in titles) result[lang].TryAdd(Normalize(p.Value.GetString()!), p.Name);
        }
        return result;
    }
}
