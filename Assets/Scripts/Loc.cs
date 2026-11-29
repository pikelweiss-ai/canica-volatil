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
        var file = Resources.Load<TextAsset>("Idiomes");
        if (file == null) return;
        foreach (var raw in file.text.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (line.Length == 0 || line[0] == '#') continue;
            var cells = line.Split('\t');
            if (cells.Length < 4) continue;
            for (int i = 0; i < cells.Length; i++) cells[i] = cells[i].Replace("\\n", "\n");
            if (cells[0].Contains("{0}"))
                patterns.Add((new Regex("^" + Regex.Escape(cells[0]).Replace("\\{0}", "(.+?)").Replace("\\{1}", "(.+?)") + "$", RegexOptions.Singleline), cells));
            else table[cells[0]] = cells;
        }
    }

    // Per a posar-ho en codi quan cal compondre el text abans de pintar-lo
    public static string T(string source)
    {
        Load();
        if (current == Language.Valencia || string.IsNullOrEmpty(source)) return source;
        if (TryTranslate(source, out var whole)) return whole;
        if (source.IndexOf('\n') < 0) return source;
        var lines = source.Split('\n');
        bool any = false;
        for (int i = 0; i < lines.Length; i++)
            if (TryTranslate(lines[i], out var translated)) { lines[i] = translated; any = true; }
        return any ? string.Join("\n", lines) : source;
    }

    static bool TryTranslate(string source, out string result)
    {
        result = null;
        if (source.Length == 0 || source.Length > 400) return false;
        int column = (int)current;
        if (table.TryGetValue(source, out var cells)) { result = Visual(cells[column]); return result.Length > 0; }
        foreach (var entry in patterns)
        {
            var match = entry.pattern.Match(source);
            if (!match.Success) continue;
            string text = entry.values[column];
            for (int g = 1; g < match.Groups.Count; g++) text = text.Replace("{" + (g - 1) + "}", match.Groups[g].Value);
            result = Visual(text);
            return result.Length > 0;
        }
        return false;
    }

    public static void Apply(TMP_Text text)
    {
        Load();
        if (current == Language.Valencia || text == null) return;
        if (text.GetComponentInParent<TMP_InputField>() != null && text.richText == false) return; // el que escriu el jugador no es toca
        string source = text.text;
        string translated = T(source);
        if (!ReferenceEquals(translated, source) && translated != source) text.text = translated;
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
