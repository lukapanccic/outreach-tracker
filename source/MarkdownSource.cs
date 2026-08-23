using System.Text;
using System.Text.RegularExpressions;

namespace OutreachTracker;

/// Cita fajlove koje proizvode promptovi. NIKAD u njih ne pise.
/// Sluzi za prvo punjenje baze i za pokupljanje novih kontakata.
public class MarkdownSource
{
    public string Root { get; }
    public MarkdownSource(string root) { Root = root; }

    public string OutreachDir => Path.Combine(Root, "outreach");
    public string TrackerPath => Path.Combine(OutreachDir, "outreach-tracker.md");
    public string PorukeDir => Path.Combine(OutreachDir, "poruke");
    public string ResultsPath => Path.Combine(Root, "results.md");

    // ---------------- pomocno ----------------

    public static string Strip(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s)
            sb.Append(char.ToLowerInvariant(ch) switch
            {
                'š' => 's', 'đ' => 'd', 'č' => 'c', 'ć' => 'c', 'ž' => 'z',
                _ => char.ToLowerInvariant(ch)
            });
        return sb.ToString();
    }

    static string Unesc(string? s) => (s ?? "").Replace("<br>", "\n").Trim();

    static List<string> SplitRow(string line)
    {
        var cells = new List<string>();
        var cur = new StringBuilder();
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '\\' && i + 1 < line.Length && line[i + 1] == '|') { cur.Append('|'); i++; }
            else if (c == '|') { cells.Add(cur.ToString()); cur.Clear(); }
            else cur.Append(c);
        }
        cells.Add(cur.ToString());
        if (cells.Count > 0 && cells[0].Trim().Length == 0) cells.RemoveAt(0);
        if (cells.Count > 0 && cells[^1].Trim().Length == 0) cells.RemoveAt(cells.Count - 1);
        for (int i = 0; i < cells.Count; i++) cells[i] = cells[i].Trim();
        return cells;
    }

    static bool IsSeparator(List<string> cells) =>
        cells.Count > 0 && cells.All(c => c.Length > 0 && c.All(ch => ch == '-' || ch == ':'));

    static Dictionary<string, int> BuildMap(List<string> cells)
    {
        var m = new Dictionary<string, int>();
        for (int i = 0; i < cells.Count; i++)
        {
            var h = Strip(cells[i]);
            if (h.Contains("datum")) m["prep"] = i;
            else if (h.Contains("firma")) m["firma"] = i;
            else if (h.Contains("nalog")) m["nalog"] = i;
            else if (h.Contains("kanal")) m["kanal"] = i;
            else if (h.Contains("status")) m["status"] = i;
            else if (h.Contains("poslato")) m["sent"] = i;
            else if (h.Contains("follow")) m["fu"] = i;
            else if (h.Contains("odgovor")) m["resp"] = i;
            else if (h.Contains("poruka")) m["msg"] = i;
        }
        return m;
    }

    static string Cell(List<string> cells, Dictionary<string, int> m, string key) =>
        m.TryGetValue(key, out var i) && i < cells.Count ? Unesc(cells[i]) : "";

    // ---------------- kontakti ----------------

    public List<Contact> ReadContacts()
    {
        var list = new List<Contact>();
        if (!File.Exists(TrackerPath)) return list;

        Dictionary<string, int>? map = null;
        foreach (var raw in File.ReadAllLines(TrackerPath))
        {
            var line = raw.Trim();
            if (!line.StartsWith("|")) continue;
            var cells = SplitRow(line);
            if (cells.Count == 0 || IsSeparator(cells)) continue;

            if (map == null)
            {
                if (cells.Any(c => Strip(c).Contains("firma"))) map = BuildMap(cells);
                continue;
            }

            var ct = new Contact
            {
                DatePrepared = Cell(cells, map, "prep"),
                Firma = Cell(cells, map, "firma"),
                Nalog = Cell(cells, map, "nalog"),
                Kanal = Cell(cells, map, "kanal"),
                Status = Cell(cells, map, "status"),
                SentDate = Cell(cells, map, "sent"),
                FollowUpSentDate = Cell(cells, map, "fu"),
                Response = Cell(cells, map, "resp"),
                MessageFile = Cell(cells, map, "msg"),
            };
            if (string.IsNullOrWhiteSpace(ct.Firma) && string.IsNullOrWhiteSpace(ct.Nalog)) continue;
            if (string.IsNullOrWhiteSpace(ct.Status)) ct.Status = "pripremljeno";
            list.Add(ct);
        }
        return list;
    }

    // ---------------- oglasi iz results.md ----------------

    static readonly Regex FenceRx = new(@"```[\s\S]*?```", RegexOptions.Compiled);
    static readonly Regex EntryAdRx = new(@"^##[^\n]*?ad-(\d+)", RegexOptions.Compiled | RegexOptions.Multiline);
    static readonly Regex PublishedRx =
        new(@"^[ \t]*OBJAVLJENO DO:[ \t]*(?:ad-)?(\d+)[ \t]*$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Multiline);

    public string ReadResultsRaw()
    {
        try { return File.Exists(ResultsPath) ? File.ReadAllText(ResultsPath) : ""; }
        catch { return ""; }
    }

    public int? ReadPublishedUpTo()
    {
        var m = PublishedRx.Match(ReadResultsRaw());
        return m.Success && int.TryParse(m.Groups[1].Value, out var n) ? n : null;
    }

    static string Field(string body, string label)
    {
        var rx = new Regex(@"^\*\*" + Regex.Escape(label) + @":\*\*[ \t]*(.*)$", RegexOptions.Multiline);
        var m = rx.Match(body);
        return m.Success ? m.Groups[1].Value.Trim() : "";
    }

    static string NumOrEmpty(string raw)
    {
        raw = (raw ?? "").Trim();
        if (raw.Length == 0) return "";
        var low = raw.ToLowerInvariant();
        if (low is "none" or "nema" or "no" or "-" or "n/a") return "0";
        var digits = new string(raw.SkipWhile(c => !char.IsDigit(c)).TakeWhile(char.IsDigit).ToArray());
        return digits;
    }

    public Dictionary<int, AdResults> ReadAdResults()
    {
        var map = new Dictionary<int, AdResults>();
        var text = ReadResultsRaw();
        if (text.Length == 0) return map;

        int at = text.IndexOf("## Entries", StringComparison.OrdinalIgnoreCase);
        if (at >= 0) text = text.Substring(at);

        foreach (Match block in FenceRx.Matches(text))
        {
            var body = block.Value;
            var m = EntryAdRx.Match(body);
            if (!m.Success || !int.TryParse(m.Groups[1].Value, out var n)) continue;
            if (map.ContainsKey(n)) continue;
            map[n] = ParseEntry(body);
        }
        return map;
    }

    static AdResults ParseEntry(string body)
    {
        var r = new AdResults
        {
            Pregledi   = NumOrEmpty(Field(body, "Views")),
            Nepratioci = NumOrEmpty(Field(body, "From non-followers")),
            Posjete    = NumOrEmpty(Field(body, "Profile visits")),
            Pratioci   = NumOrEmpty(Field(body, "Follows")),
            Linkovi    = NumOrEmpty(Field(body, "Link taps")),
            Poruke     = NumOrEmpty(Field(body, "DMs it caused")),
            Read       = Field(body, "Luka's read"),
            Angle      = Field(body, "Angle"),
            Format     = Field(body, "Format"),
            Hook       = Field(body, "Hook (first line of caption)"),
            Cta        = Field(body, "CTA used"),
            PostedAt   = Field(body, "Posted at"),
            Leads      = Field(body, "Leads / calls / paid work from it"),
        };

        var lcss = Field(body, "Likes / Comments / Shares / Saves");
        if (lcss.Length > 0)
        {
            var parts = lcss.Split('/');
            if (parts.Length > 0) r.Lajkovi = NumOrEmpty(parts[0]);
            if (parts.Length > 1) r.Komentari = NumOrEmpty(parts[1]);
            if (parts.Length > 2) r.Podijeljeno = NumOrEmpty(parts[2]);
            if (parts.Length > 3) r.Sacuvano = NumOrEmpty(parts[3]);
        }
        return r;
    }

    // ---------------- poruke ----------------

    static List<string> Tokens(string s) =>
        Strip(s).Split(new[] { ' ', '.', '-', '_', '@', '(', ')', ',', '/', ':' },
                       StringSplitOptions.RemoveEmptyEntries)
                .Where(t => t.Length >= 4).Distinct().ToList();

    public List<string> ListPorukeFiles()
    {
        if (!Directory.Exists(PorukeDir)) return new List<string>();
        return Directory.GetFiles(PorukeDir, "*.md")
                        .OrderByDescending(f => f)
                        .Select(f => "poruke/" + Path.GetFileName(f))
                        .ToList();
    }

    public (string File, string Body) LoadMessage(Contact c)
    {
        var files = new List<string>();

        if (!string.IsNullOrWhiteSpace(c.MessageFile))
        {
            var rel = c.MessageFile.Replace('/', Path.DirectorySeparatorChar);
            foreach (var baseDir in new[] { OutreachDir, Root })
            {
                var p = Path.Combine(baseDir, rel);
                if (File.Exists(p)) { files.Add(p); break; }
            }
        }
        if (files.Count == 0 && Directory.Exists(PorukeDir))
            files.AddRange(Directory.GetFiles(PorukeDir, "*.md").OrderByDescending(f => f));

        foreach (var f in files)
        {
            string text;
            try { text = File.ReadAllText(f); } catch { continue; }
            var sec = ExtractSection(text, c);
            if (sec != null) return (Path.GetFileName(f), Clean(sec));
        }

        if (files.Count > 0)
        {
            try { return (Path.GetFileName(files[0]) + " (nije nađen dio za ovu firmu)", Clean(File.ReadAllText(files[0]))); }
            catch { }
        }
        return ("", "Nema poruke za ovu firmu.\n\nPoruke se upisuju u outreach-app\\data\\poruke.json,\npolja \"firma\" i \"nalog\" moraju odgovarati kontaktu.");
    }

    static string Clean(string raw)
    {
        var lines = raw.Replace("\r", "").Split('\n').ToList();
        for (int i = 0; i < lines.Count; i++)
        {
            var t = lines[i];
            if (t.StartsWith("> ")) lines[i] = t.Substring(2);
            else if (t.Trim() == ">") lines[i] = "";
            else if (t.StartsWith("#")) lines[i] = t.TrimStart('#', ' ');
        }
        while (lines.Count > 0 && lines[0].Trim().Length == 0) lines.RemoveAt(0);
        if (lines.Count > 0 && Regex.IsMatch(lines[0], @"^\d+\.\s")) lines.RemoveAt(0);
        while (lines.Count > 0 && lines[0].Trim().Length == 0) lines.RemoveAt(0);
        return string.Join("\n", lines).Trim();
    }

    static string? ExtractSection(string text, Contact c)
    {
        var lines = text.Replace("\r", "").Split('\n');
        var heads = new List<int>();
        for (int i = 0; i < lines.Length; i++)
            if (Regex.IsMatch(lines[i], @"^#{2,4}\s+\S")) heads.Add(i);
        if (heads.Count == 0) return null;

        var tokens = Tokens(c.Firma).Concat(Tokens(c.Nalog)).Distinct().ToList();
        if (tokens.Count == 0) return null;

        int best = -1, bestScore = 0;
        for (int k = 0; k < heads.Count; k++)
        {
            var h = Strip(lines[heads[k]]);
            int score = tokens.Count(t => h.Contains(t));
            if (score > bestScore) { bestScore = score; best = k; }
        }
        if (best < 0) return null;

        int s = heads[best];
        int e = best + 1 < heads.Count ? heads[best + 1] : lines.Length;
        return string.Join("\n", lines.Skip(s).Take(e - s)).Trim();
    }
}
