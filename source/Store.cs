using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace OutreachTracker;

// ---------------- zapisi ----------------

public class AdRecord
{
    public int Number { get; set; }
    public string Name { get; set; } = "";
    public AdResults Results { get; set; } = new();
}

/// Nova firma koju su promptovi nasli. Promptovi pisu kandidati.json.
public class Kandidat
{
    public string Firma { get; set; } = "";
    public string Nalog { get; set; } = "";
    public string Kanal { get; set; } = "";
    public string Izvor { get; set; } = "";
    public string Napomena { get; set; } = "";
    public string Datum { get; set; } = "";

    [JsonIgnore]
    public string Key => (Firma + "|" + Nalog).Trim().ToLowerInvariant();
}

/// Tekst poruke za jednu firmu. Promptovi pisu poruke.json.
public class PorukaRec
{
    public string Firma { get; set; } = "";
    public string Nalog { get; set; } = "";
    public string Kanal { get; set; } = "";
    public string Datum { get; set; } = "";
    public string Tekst { get; set; } = "";
}

// ---------------- fajlovi ----------------

class KontaktiFile { public List<Contact> Kontakti { get; set; } = new(); }

class OglasiFile
{
    public int? ObjavljenoDo { get; set; }
    public List<AdRecord> Oglasi { get; set; } = new();
}

class AppFile
{
    public int Verzija { get; set; } = 2;
    public int SljedeciId { get; set; } = 1;
    public List<string> VidjeniKljucevi { get; set; } = new();
}

class KandidatiFile { public List<Kandidat> Kandidati { get; set; } = new(); }
class PorukeFile { public List<PorukaRec> Poruke { get; set; } = new(); }

// ---------------- baza ----------------

/// Podaci aplikacije u outreach-app\data\. Svaki fajl ima tacno jednog pisca.
public class Store
{
    public static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public string Dir { get; }

    public string KontaktiPath  => Path.Combine(Dir, "kontakti.json");
    public string OglasiPath    => Path.Combine(Dir, "oglasi.json");
    public string AppPath       => Path.Combine(Dir, "app.json");
    public string KandidatiPath => Path.Combine(Dir, "kandidati.json");
    public string PorukePath    => Path.Combine(Dir, "poruke.json");

    // stanje u memoriji
    public List<Contact> Kontakti { get; private set; } = new();
    public List<AdRecord> Oglasi { get; private set; } = new();
    public int? ObjavljenoDo { get; set; }
    int _sljedeciId = 1;
    List<string> _vidjeni = new();

    public Store(string dir)
    {
        Dir = dir;
        Directory.CreateDirectory(dir);
    }

    public bool Exists => File.Exists(KontaktiPath) || File.Exists(OglasiPath);

    // ---------------- citanje / pisanje ----------------

    static T ReadFile<T>(string path) where T : new()
    {
        if (!File.Exists(path)) return new T();
        try
        {
            var txt = File.ReadAllText(path);
            if (txt.Trim().Length == 0) return new T();
            return JsonSerializer.Deserialize<T>(txt, Json) ?? new T();
        }
        catch (Exception ex)
        {
            throw new InvalidDataException($"Ne mogu pročitati {Path.GetFileName(path)}:\n{ex.Message}");
        }
    }

    static void WriteFile<T>(string path, T value)
    {
        try
        {
            if (File.Exists(path))
            {
                var bak = path + ".bak";
                var stamp = File.Exists(bak) ? File.GetLastWriteTime(bak) : DateTime.MinValue;
                if ((DateTime.Now - stamp).TotalHours >= 12) File.Copy(path, bak, true);
            }
        }
        catch { }

        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(value, Json), new UTF8Encoding(false));
        File.Copy(tmp, path, true);
        File.Delete(tmp);
    }

    public void Load()
    {
        Kontakti = ReadFile<KontaktiFile>(KontaktiPath).Kontakti;
        var og = ReadFile<OglasiFile>(OglasiPath);
        Oglasi = og.Oglasi;
        ObjavljenoDo = og.ObjavljenoDo;
        var app = ReadFile<AppFile>(AppPath);
        _sljedeciId = app.SljedeciId;
        _vidjeni = app.VidjeniKljucevi;
        Normalize();
    }

    public void Save()
    {
        Normalize();
        WriteFile(KontaktiPath, new KontaktiFile { Kontakti = Kontakti });
        WriteFile(OglasiPath, new OglasiFile { ObjavljenoDo = ObjavljenoDo, Oglasi = Oglasi });
        WriteFile(AppPath, new AppFile { SljedeciId = _sljedeciId, VidjeniKljucevi = _vidjeni });
    }

    void Normalize()
    {
        foreach (var c in Kontakti)
        {
            if (c.Id <= 0) c.Id = _sljedeciId++;
            if (string.IsNullOrWhiteSpace(c.Status)) c.Status = "pripremljeno";
        }
        if (Kontakti.Count > 0) _sljedeciId = Math.Max(_sljedeciId, Kontakti.Max(x => x.Id) + 1);
        if (_sljedeciId < 1) _sljedeciId = 1;
    }

    public Contact Add(Contact c)
    {
        c.Id = _sljedeciId++;
        Kontakti.Add(c);
        Vidjeno(c.Key);
        return c;
    }

    public void Vidjeno(string key)
    {
        if (!string.IsNullOrWhiteSpace(key) && !_vidjeni.Contains(key)) _vidjeni.Add(key);
    }

    public bool JeVidjen(string key) => _vidjeni.Contains(key);

    public AdRecord AdFor(int number, string name)
    {
        var r = Oglasi.FirstOrDefault(x => x.Number == number);
        if (r == null) { r = new AdRecord { Number = number, Name = name }; Oglasi.Add(r); }
        if (!string.IsNullOrWhiteSpace(name)) r.Name = name;
        return r;
    }

    // ---------------- fajlovi koje pisu promptovi ----------------

    public List<Kandidat> ReadKandidati() => ReadFile<KandidatiFile>(KandidatiPath).Kandidati;
    public List<PorukaRec> ReadPoruke() => ReadFile<PorukeFile>(PorukePath).Poruke;

    /// Prebaci nove kandidate u kontakte. Obrisani se ne vracaju.
    public int PokupiKandidate()
    {
        int dodato = 0;
        foreach (var k in ReadKandidati())
        {
            if (string.IsNullOrWhiteSpace(k.Firma) && string.IsNullOrWhiteSpace(k.Nalog)) continue;
            if (JeVidjen(k.Key)) continue;
            Add(new Contact
            {
                Firma = k.Firma,
                Nalog = k.Nalog,
                Kanal = string.IsNullOrWhiteSpace(k.Kanal) ? "Instagram DM" : k.Kanal,
                DatePrepared = string.IsNullOrWhiteSpace(k.Datum)
                    ? DateTime.Today.ToString("yyyy-MM-dd") : k.Datum,
                Status = "pripremljeno",
                Response = ""
            });
            dodato++;
        }
        if (dodato > 0) Save();
        return dodato;
    }

    // ---------------- snimak za undo ----------------

    public string Snapshot() => JsonSerializer.Serialize(new Snap
    { Kontakti = Kontakti, Oglasi = Oglasi, ObjavljenoDo = ObjavljenoDo, SljedeciId = _sljedeciId, Vidjeni = _vidjeni }, Json);

    public void Restore(string json)
    {
        var s = JsonSerializer.Deserialize<Snap>(json, Json);
        if (s == null) return;
        Kontakti = s.Kontakti; Oglasi = s.Oglasi; ObjavljenoDo = s.ObjavljenoDo;
        _sljedeciId = s.SljedeciId; _vidjeni = s.Vidjeni;
        Save();
    }

    class Snap
    {
        public List<Contact> Kontakti { get; set; } = new();
        public List<AdRecord> Oglasi { get; set; } = new();
        public int? ObjavljenoDo { get; set; }
        public int SljedeciId { get; set; } = 1;
        public List<string> Vidjeni { get; set; } = new();
    }

    // ---------------- prvo punjenje ----------------

    public class ImportReport
    {
        public int Kontakti, Oglasi, Poruke;
        public bool BiloObjavljeno;
        public override string ToString() =>
            Lang.T("migration.report", Kontakti, Oglasi, Poruke) +
            (BiloObjavljeno ? Lang.T("migration.report.published") : "");
    }

    /// Iz starog jednog fajla (podaci.json) ili iz markdowna.
    public ImportReport Migrate(MarkdownSource md)
    {
        var rep = new ImportReport();
        var stari = Path.Combine(Dir, "podaci.json");

        if (File.Exists(stari))
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(stari));
                var root = doc.RootElement;
                if (root.TryGetProperty("Kontakti", out var ks))
                    foreach (var k in ks.EnumerateArray())
                    {
                        var c = k.Deserialize<Contact>(Json);
                        if (c != null) { Kontakti.Add(c); Vidjeno(c.Key); rep.Kontakti++; }
                    }
                if (root.TryGetProperty("Oglasi", out var os))
                    foreach (var o in os.EnumerateArray())
                    {
                        var a = o.Deserialize<AdRecord>(Json);
                        if (a != null) { Oglasi.Add(a); rep.Oglasi++; }
                    }
                if (root.TryGetProperty("ObjavljenoDo", out var od) && od.ValueKind == JsonValueKind.Number)
                    ObjavljenoDo = od.GetInt32();
                if (root.TryGetProperty("NextContactId", out var ni) && ni.ValueKind == JsonValueKind.Number)
                    _sljedeciId = ni.GetInt32();
            }
            catch { }
        }

        if (rep.Kontakti == 0)
            foreach (var c in md.ReadContacts()) { Add(c); rep.Kontakti++; }

        if (rep.Oglasi == 0)
            foreach (var (num, res) in md.ReadAdResults()) { AdFor(num, "").Results = res; rep.Oglasi++; }

        if (ObjavljenoDo == null) ObjavljenoDo = md.ReadPublishedUpTo();
        rep.BiloObjavljeno = ObjavljenoDo != null;

        // poruke: prebaci ono sto app trenutno prikazuje, da se nista ne izgubi
        if (!File.Exists(PorukePath))
        {
            var poruke = new List<PorukaRec>();
            foreach (var c in Kontakti)
            {
                var (_, body) = md.LoadMessage(c);
                if (string.IsNullOrWhiteSpace(body) || body.StartsWith("(nema")) continue;
                poruke.Add(new PorukaRec
                { Firma = c.Firma, Nalog = c.Nalog, Kanal = c.Kanal, Datum = c.DatePrepared, Tekst = body });
            }
            if (poruke.Count > 0)
            {
                WriteFile(PorukePath, new PorukeFile { Poruke = poruke });
                rep.Poruke = poruke.Count;
            }
        }

        if (!File.Exists(KandidatiPath))
            WriteFile(KandidatiPath, new KandidatiFile());

        Save();
        return rep;
    }
}
