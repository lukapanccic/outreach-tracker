using System.Text;
using System.Text.RegularExpressions;

namespace OutreachTracker;

/// Sve sto app cuva ide kroz Store (outreach-app\data\podaci.json).
/// Markdown fajlove promptova samo cita, nikad ne mijenja.
public class Repository
{
    public string Root { get; }
    public Store Store { get; }
    public MarkdownSource Md { get; }

    public string DataDir { get; }
    public string OutreachDir => Md.OutreachDir;

    /// Poruka poslije prvog punjenja baze, ako ga je bilo.
    public string? MigrationNote { get; private set; }
    public int ImportedNow { get; private set; }

    public Repository(string root)
    {
        Root = root;
        Md = new MarkdownSource(root);
        DataDir = Path.Combine(root, "outreach-app", "data");
        Store = new Store(DataDir);

        if (!Store.Exists)
        {
            var rep = Store.Migrate(Md);
            MigrationNote = rep.Kontakti + rep.Oglasi > 0
                ? Lang.T("migration.migrated", rep)
                : Lang.T("migration.emptyDb");
            Exporter.WriteSchemaDoc(this);
        }
        else
        {
            Store.Load();
            ImportedNow = Store.PokupiKandidate();
        }
    }

    public static string Strip(string s) => MarkdownSource.Strip(s);



    // ---------------- undo ----------------

    public string Snapshot() => Store.Snapshot();
    public void Restore(string json) => Store.Restore(json);

    // ---------------- kontakti ----------------

    public List<Contact> LoadContacts() => Store.Kontakti.Select(Clone).ToList();

    public void SaveContacts(List<Contact> contacts)
    {
        foreach (var c in contacts) Store.Vidjeno(c.Key);
        Store.Kontakti.Clear();
        Store.Kontakti.AddRange(contacts.Select(Clone));
        Store.Save();
    }

    static Contact Clone(Contact c) => new()
    {
        Id = c.Id, DatePrepared = c.DatePrepared, Firma = c.Firma, Nalog = c.Nalog,
        Kanal = c.Kanal, Status = c.Status, SentDate = c.SentDate,
        FollowUpSentDate = c.FollowUpSentDate, Response = c.Response, MessageFile = c.MessageFile
    };

    public List<string> ListPorukeFiles()
    {
        var l = new List<string> { "poruke.json" };
        l.AddRange(Md.ListPorukeFiles());
        return l;
    }
    public (string File, string Body) LoadMessage(Contact c)
    {
        var nalog = Strip(c.Nalog);
        var firma = Strip(c.Firma);

        foreach (var p in Store.ReadPoruke())
        {
            bool match =
                (nalog.Length > 2 && Strip(p.Nalog) == nalog) ||
                (firma.Length > 2 && Strip(p.Firma) == firma);
            if (match && !string.IsNullOrWhiteSpace(p.Tekst))
                return ("poruke.json", p.Tekst.Trim());
        }

        // rezerva dok promptovi ne predju na JSON
        return Md.LoadMessage(c);
    }

    // ---------------- oglasi ----------------

    static readonly Regex AdDirRx = new(@"^(\d{4}-\d{2}-\d{2})-(ad-.+)$", RegexOptions.Compiled);
    static readonly Regex AdNumRx = new(@"^ad-(\d+)", RegexOptions.Compiled);

    public List<Ad> LoadAds()
    {
        var list = new List<Ad>();
        if (!Directory.Exists(Root)) return list;

        foreach (var dir in Directory.GetDirectories(Root))
        {
            var m = AdDirRx.Match(Path.GetFileName(dir));
            if (!m.Success) continue;

            var ad = new Ad { Date = m.Groups[1].Value, Name = m.Groups[2].Value, FolderPath = dir };
            var num = AdNumRx.Match(ad.Name);
            if (num.Success && int.TryParse(num.Groups[1].Value, out var n)) ad.Number = n;

            try
            {
                var cap = Directory.GetFiles(dir, "*caption*.txt").FirstOrDefault();
                if (cap != null) { ad.CaptionFile = cap; ad.Caption = File.ReadAllText(cap).Trim(); }

                ad.Images = Directory.GetFiles(dir, "*.png").OrderBy(x => x).ToList();
                ad.SlideCount = Directory.GetFiles(dir, "*.html")
                                         .Count(f => !Path.GetFileName(f).StartsWith("_"));
            }
            catch { }

            if (ad.Number != null)
            {
                var rec = Store.Oglasi.FirstOrDefault(x => x.Number == ad.Number.Value);
                if (rec != null) ad.Results = rec.Results;
                ad.IsPosted = Store.ObjavljenoDo != null && ad.Number.Value <= Store.ObjavljenoDo.Value;
            }
            ad.Notes = ad.Results.Read;
            list.Add(ad);
        }

        return list.OrderByDescending(a => a.Date).ThenBy(a => a.Name).ToList();
    }

    /// Upisuje brojke oglasa u bazu.
    public void SaveEntry(Ad ad)
    {
        if (ad.Number == null) return;
        var rec = Store.AdFor(ad.Number.Value, ad.Name);
        rec.Results = ad.Results;
        Store.Save();
    }

    public int? ReadPublishedUpTo() => Store.ObjavljenoDo;

    public void SetPublishedUpTo(int n)
    {
        Store.ObjavljenoDo = n <= 0 ? null : n;
        Store.Save();
    }

    /// Caption je materijal oglasa, ostaje u folderu.
    public void SaveAd(Ad ad)
    {
        if (!Directory.Exists(ad.FolderPath)) return;
        var capFile = string.IsNullOrWhiteSpace(ad.CaptionFile)
            ? Path.Combine(ad.FolderPath, ad.Name + "-caption.txt")
            : ad.CaptionFile;
        File.WriteAllText(capFile, ad.Caption ?? "", new UTF8Encoding(false));
        ad.CaptionFile = capFile;
    }

    public Ad CreateAd(string date, string name, string caption)
    {
        if (!name.StartsWith("ad-")) name = "ad-" + name;
        var dir = Path.Combine(Root, $"{date}-{name}");
        Directory.CreateDirectory(dir);
        var ad = new Ad { Date = date, Name = name, FolderPath = dir, Caption = caption };
        SaveAd(ad);
        return ad;
    }

    // ---------------- izvoz ----------------


    // ---------------- prepoznavanje foldera ----------------

    public static bool LooksLikeRoot(string dir)
    {
        try
        {
            if (!Directory.Exists(dir)) return false;
            if (File.Exists(Path.Combine(dir, "outreach", "outreach-tracker.md"))) return true;
            if (File.Exists(Path.Combine(dir, "outreach-app", "data", "kontakti.json"))) return true;
            if (File.Exists(Path.Combine(dir, "outreach-app", "data", "podaci.json"))) return true;
            return Directory.GetDirectories(dir).Any(d => AdDirRx.IsMatch(Path.GetFileName(d)));
        }
        catch { return false; }
    }
}
