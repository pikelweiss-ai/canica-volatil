using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

// v1.7: idiomes. El joc s'escriu en valencià; en els altres idiomes, cada text es busca en
// Resources/Idiomes.txt (una línia per frase: valencià ⇥ castellà ⇥ anglés ⇥ hebreu) just abans de pintar-lo.
// Una frase que no està a la taula es queda en valencià. «{0}», «{1}» valen per a noms i números.
public static class Loc
{
    public enum Language { Valencia, Castellano, English, Hebrew }
    public static readonly string[] Names = { "VALENCIÀ", "CASTELLANO", "ENGLISH", "עברית" };
    const string Preference = "Language";

    static bool loaded;
    static Language current;
    static readonly Dictionary<string, string[]> table = new Dictionary<string, string[]>();
    static readonly List<(Regex pattern, string[] values)> patterns = new List<(Regex, string[])>();

    public static Language Current
    {
        get { Load(); return current; }
        set
        {
            Load();
            current = value;
            PlayerPrefs.SetInt(Preference, (int)value);
            PlayerPrefs.Save();
        }
    }

    public static int Entries { get { Load(); return table.Count + patterns.Count; } }

    static void Load()
    {
        if (loaded) return;
        loaded = true;
        current = (Language)Mathf.Clamp(PlayerPrefs.GetInt(Preference, 0), 0, 3);
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i + 1 < args.Length; i++)
            if (args[i] == "-canicaLang" && int.TryParse(args[i + 1], out int forced)) current = (Language)Mathf.Clamp(forced, 0, 3);
        for (int i = 0; i + 1 < args.Length; i++)
            if (args[i] == "-canicaLocLog") logPath = args[i + 1];
        // La taula principal (Idiomes.txt) i les parts de Resources/Traduccions/*.txt (v1.7.1: una per tema)
        var files = new List<TextAsset>();
        var main = Resources.Load<TextAsset>("Idiomes");
        if (main != null) files.Add(main);
        files.AddRange(Resources.LoadAll<TextAsset>("Traduccions"));
        foreach (var file in files)
            foreach (var raw in file.text.Split('\n'))
            {
                var line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;
                var cells = line.Split('\t');
                if (cells.Length < 4) continue;
                for (int i = 0; i < cells.Length; i++) cells[i] = cells[i].Replace("\\n", "\n");
                if (cells[0].StartsWith("~")) fragments.Add((cells[0].Substring(1), cells));
                else if (cells[0].Contains("{0}"))
                    patterns.Add((new Regex("^" + Regex.Replace(Regex.Escape(cells[0]), @"\\\{\d\}", "(.+?)") + "$", RegexOptions.Singleline), cells));
                else table[cells[0]] = cells;
            }
        fragments.Sort((a, b) => b.key.Length.CompareTo(a.key.Length)); // els trossos més llargs primer
    }

    // v1.7.1: trossos («~» a la taula) que es canvien dins de textos compostos (noms, números i etiquetes pel mig) sense traducció exacta
    static readonly List<(string key, string[] values)> fragments = new List<(string, string[])>();

    // v1.7.1: -canicaLocLog <fitxer>: apunta cada text visible que NO té traducció (per a trobar el que falta). Una línia per frase, amb \n escrit.
    static string logPath;
    static readonly HashSet<string> logged = new HashSet<string>();
    static readonly HashSet<string> produced = new HashSet<string>();
    public static int MissingCount => logged.Count;
    static void LogMissing(string source)
    {
        if (logPath == null || produced.Contains(source)) return;
        bool letters = false;
        foreach (char c in source) if (char.IsLetter(c)) { letters = true; break; }
        if (!letters || !logged.Add(source)) return;
        try { System.IO.File.AppendAllText(logPath, source.Replace("\n", "\\n") + "\n"); } catch { }
    }

    // Per a posar-ho en codi quan cal compondre el text abans de pintar-lo
    public static string T(string source)
    {
        Load();
        if (current == Language.Valencia || string.IsNullOrEmpty(source)) return source;
        if (produced.Contains(source)) return source;                 // ja és una traducció: no es torna a tocar
        if (cache.TryGetValue(source, out var cached)) return cached;
        string result = Translate(source);
        if (cache.Count > 6000) cache.Clear();
        cache[source] = result;
        return result;
    }
    static readonly Dictionary<string, string> cache = new Dictionary<string, string>();

    static string Translate(string source)
    {
        if (TryTranslate(source, out var whole)) return whole;
        var lines = source.Split('\n');
        bool any = false;
        for (int i = 0; i < lines.Length; i++)
            if (TryLine(lines[i], out var translated)) { lines[i] = translated; any = true; }
            else LogMissing(lines[i]);
        if (!any) return source;
        string joined = string.Join("\n", lines);
        produced.Add(joined);
        return joined;
    }

    // Traducció «lògica» (sense girar l'hebreu) d'un text sencer: exacta o per patró
    static bool Logical(string source, out string logical)
    {
        logical = null;
        if (source.Length == 0 || source.Length > 1500) return false;
        int column = (int)current;
        if (table.TryGetValue(source, out var cells)) { logical = cells[column]; return logical.Length > 0; }
        foreach (var entry in patterns)
        {
            var match = entry.pattern.Match(source);
            if (!match.Success) continue;
            string text = entry.values[column];
            // els trossos variables que tenen traducció exacta (qualitats, noms d'armes...) també es tradueixen
            for (int g = 1; g < match.Groups.Count; g++)
            {
                string piece = match.Groups[g].Value;
                text = text.Replace("{" + (g - 1) + "}", Logical(piece, out var inner) ? inner : LogicalList(piece));
            }
            logical = text;
            return logical.Length > 0;
        }
        return false;
    }

    // «A, B, C»: si cada part té traducció exacta, la llista traduïda; si no, tal qual
    static string LogicalList(string piece)
    {
        if (!piece.Contains(", ")) return piece;
        var parts = piece.Split(new[] { ", " }, System.StringSplitOptions.None);
        for (int i = 0; i < parts.Length; i++)
            if (!Logical(parts[i], out parts[i])) return piece;
        return string.Join(", ", parts);
    }

    static bool TryTranslate(string source, out string result)
    {
        result = null;
        if (!Logical(source, out var logical)) return false;
        result = Visual(logical);
        produced.Add(result);
        foreach (var line in result.Split('\n')) produced.Add(line);
        return true;
    }

    static readonly Regex wrapper = new Regex(@"^((?:<[^/>][^>]*>)+)(.+?)((?:</[^>]+>)+)$", RegexOptions.Singleline);
    static readonly Regex bullet =new Regex(@"^(\s*[·•▪●]\s*)(.+)$", RegexOptions.Singleline);

    // Una línia d'un text de diverses línies: exacta, amb vinyeta davant, llista separada per comes o amb trossos
    static bool TryLine(string line, out string result)
    {
        result = null;
        if (line.Length == 0) return false;
        if (TryTranslate(line, out result)) return true;
        var wrapped = wrapper.Match(line);   // <color=...>text</color>, <noparse>text</noparse>, <mark=...>...: es tradueix el que hi ha dins
        if (wrapped.Success && TryLine(wrapped.Groups[2].Value, out var inside))
        {
            result = wrapped.Groups[1].Value + inside + wrapped.Groups[3].Value;
            produced.Add(result);
            return true;
        }
        var b = bullet.Match(line);
        if (b.Success && TryLine(b.Groups[2].Value, out var rest))
        {
            result = HasHebrew(rest) ? rest + " " + b.Groups[1].Value.Trim() : b.Groups[1].Value + rest;   // en hebreu la vinyeta va a la dreta
            produced.Add(result);
            return true;
        }
        if (line.Contains(", "))
        {
            var parts = line.Split(new[] { ", " }, System.StringSplitOptions.None);
            var done = new string[parts.Length]; bool all = true;
            for (int i = 0; i < parts.Length && all; i++) all = Logical(parts[i], out done[i]);
            if (all) { result = Visual(string.Join(", ", done)); produced.Add(result); return true; }
        }
        int column = (int)current;
        string composed = line; bool changed = false;
        foreach (var piece in fragments)
            if (composed.Contains(piece.key)) { composed = composed.Replace(piece.key, piece.values[column]); changed = true; }
        if (!changed) return false;
        LogMissing("~" + line + "  =>  " + composed);
        result = Visual(composed);
        produced.Add(result);
        return true;
    }

    static bool HasHebrew(string text) { foreach (char c in text) if (IsHebrew(c)) return true; return false; }

    public static void Apply(TMP_Text text)
    {
        Load();
        if (current == Language.Valencia || text == null) return;
        if (text.GetComponentInParent<TMP_InputField>() != null && text.richText == false) return; // el que escriu el jugador no es toca
        string source = text.text;
        string translated = T(source);
        if (!ReferenceEquals(translated, source) && translated != source) { text.text = translated; watch.Add(text); }
    }

    // v1.7.1: textos que el codi torna a escriure en valencià a cada fotograma (barres d'estat, etiquetes de l'editor...): el canvi de text
    // només avisa DESPRÉS de pintar, i es veia sempre el valencià. Ací es tornen a traduir abans de pintar (LateUpdate).
    static readonly HashSet<TMP_Text> watch = new HashSet<TMP_Text>();
    static readonly List<TMP_Text> dead = new List<TMP_Text>();
    public static bool Watching(TMP_Text text) => watch.Contains(text);
    public static int Watched => watch.Count;
    public static int SweepFixes, SweepRuns;
    public static void Sweep()
    {
        if (current == Language.Valencia || watch.Count == 0) return;
        dead.Clear(); SweepRuns++;
        foreach (var text in watch)
        {
            if (text == null) { dead.Add(text); continue; }
            if (!text.isActiveAndEnabled) continue;
            string source = text.text;
            if (produced.Contains(source)) continue;
            string translated = T(source);
            if (!ReferenceEquals(translated, source) && translated != source) { text.text = translated; SweepFixes++; }
        }
        foreach (var gone in dead) watch.Remove(gone);
    }

    // ---------- Hebreu: s'escriu de dreta a esquerra ----------
    // TextMeshPro pinta d'esquerra a dreta, així que posem les lletres en l'ordre en què s'han de vore.
    // Els números i les paraules llatines conserven el seu ordre.
    static bool IsHebrew(char c) => c >= '֐' && c <= '׿';

    public static string Visual(string logical)
    {
        if (string.IsNullOrEmpty(logical)) return logical;
        bool any = false;
        foreach (char c in logical) if (IsHebrew(c)) { any = true; break; }
        if (!any) return logical;
        var lines = logical.Split('\n');
        for (int i = 0; i < lines.Length; i++) lines[i] = VisualLine(lines[i]);
        return string.Join("\n", lines);
    }

    static string VisualLine(string line)
    {
        // Trossos: etiquetes <...>, paraules llatines o números (es queden igual) i la resta (es giren)
        var parts = new List<string>();
        var matches = Regex.Matches(line, "<[^>]*>|[A-Za-z0-9À-ÿ]+(?:[.,:+/%\\-][A-Za-z0-9À-ÿ]+)*%?|.", RegexOptions.Singleline);
        foreach (Match m in matches) parts.Add(m.Value);
        parts.Reverse();
        var result = new StringBuilder();
        foreach (var part in parts)
        {
            if (part.Length == 1)
            {
                char c = part[0];
                result.Append(c == '(' ? ')' : c == ')' ? '(' : c);
            }
            else result.Append(part);
        }
        return result.ToString();
    }

    // La font a usar per a un text amb lletres hebrees (null si no en té). Com a recanvi de la font del joc
    // algunes lletres eixien en blanc; escrivint tot el text amb la font del sistema es veuen totes.
    public static TMP_FontAsset HebrewFontFor(string text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        bool any = false;
        foreach (char c in text) if (IsHebrew(c)) { any = true; break; }
        if (!any) return null;
        EnsureHebrewFont(GameTypography.Font, true);
        return hebrewFallback;
    }

    // La font del joc no té lletres hebrees: afegim la del sistema com a recanvi
    static TMP_FontAsset hebrewFallback;
    const string HebrewLetters = "אבגדהוזחטיךכלםמןנסעףפץצקרשת־׳״";
    // force: el selector d'idioma ha de poder escriure «עברית» encara que s'estiga en un altre idioma
    public static void EnsureHebrewFont(TMP_FontAsset main, bool force = false)
    {
        if (main == null || (!force && Current != Language.Hebrew)) return;
        if (hebrewFallback == null)
        {
            foreach (var family in new[] { "Arial", "DejaVu Sans", "Noto Sans Hebrew", "Liberation Sans", "Roboto" })
            {
                try { hebrewFallback = TMP_FontAsset.CreateFontAsset(family, "Bold", 48) ?? TMP_FontAsset.CreateFontAsset(family, "Regular", 48); }
                catch { hebrewFallback = null; }
                if (hebrewFallback != null) break;
            }
            // Totes les lletres de colp: afegint-les a poc a poc, algunes eixien en blanc als textos xicotets
            if (hebrewFallback != null) hebrewFallback.TryAddCharacters(HebrewLetters);
        }
        if (hebrewFallback == null) return;
        if (main.fallbackFontAssetTable == null) main.fallbackFontAssetTable = new List<TMP_FontAsset>();
        if (!main.fallbackFontAssetTable.Contains(hebrewFallback)) main.fallbackFontAssetTable.Add(hebrewFallback);
    }
}
