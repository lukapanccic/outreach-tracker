using System.Text.Json.Serialization;

namespace OutreachTracker;

public class Contact
{
    /// Stalni broj. Ne mijenja se ni kad preimenujes firmu.
    public int Id { get; set; }

    public string DatePrepared { get; set; } = "";
    public string Firma { get; set; } = "";
    public string Nalog { get; set; } = "";
    public string Kanal { get; set; } = "";
    public string Status { get; set; } = "pripremljeno";
    public string SentDate { get; set; } = "";
    public string FollowUpSentDate { get; set; } = "";
    public string Response { get; set; } = "";
    public string MessageFile { get; set; } = "";

    public static readonly string[] Statuses = { "pripremljeno", "poslato", "odgovorio", "odbio", "gotovo" };
    public static readonly string[] Kanali = { "Instagram DM", "Poziv", "Poziv, pa mejl", "Poziv, pa Viber", "Viber", "Mejl" };

    /// Stabilan kljuc za pronalazenje reda poslije ponovnog citanja fajla.
    [JsonIgnore]
    public string Key => (Firma + "|" + Nalog).Trim().ToLowerInvariant();

    [JsonIgnore]
    public DateTime? SentDateParsed => DateTime.TryParse(SentDate, out var d) ? d : null;
    [JsonIgnore]
    public DateTime? DatePreparedParsed => DateTime.TryParse(DatePrepared, out var d) ? d : null;

    public bool IsFollowUpDue()
    {
        if (Status != "poslato") return false;
        if (!string.IsNullOrWhiteSpace(Response)) return false;
        if (!string.IsNullOrWhiteSpace(FollowUpSentDate)) return false;
        var sent = SentDateParsed;
        if (sent == null) return false;
        return (DateTime.Today - sent.Value.Date).Days >= Settings.Current.FollowUpDays;
    }

    public bool IsStalePrepared()
    {
        if (Status != "pripremljeno") return false;
        var prep = DatePreparedParsed;
        if (prep == null) return false;
        return (DateTime.Today - prep.Value.Date).Days >= Settings.Current.StaleDays;
    }

    public int DaysWaiting()
    {
        var sent = SentDateParsed;
        return sent == null ? 0 : (DateTime.Today - sent.Value.Date).Days;
    }
}

/// Brojke za jedan oglas. Zive u results.md, u bloku pod "## Entries",
/// istom onom koji ti vec rucno popunjavas i koji cita nocni task.
public class AdResults
{
    public string Pregledi { get; set; } = "";        // Views
    public string Nepratioci { get; set; } = "";      // From non-followers (%)
    public string Lajkovi { get; set; } = "";         // Likes    \
    public string Komentari { get; set; } = "";       // Comments  \ jedan red
    public string Podijeljeno { get; set; } = "";     // Shares    /
    public string Sacuvano { get; set; } = "";        // Saves    /
    public string Posjete { get; set; } = "";         // Profile visits
    public string Pratioci { get; set; } = "";        // Follows
    public string Linkovi { get; set; } = "";         // Link taps
    public string Poruke { get; set; } = "";          // DMs it caused

    /// "Luka's read" iz istog bloka.
    public string Read { get; set; } = "";

    // Slobodan tekst iz templejta - app ih ne mijenja, ali ih cuva da se ne izgube.
    public string Angle { get; set; } = "";
    public string Format { get; set; } = "";
    public string Hook { get; set; } = "";
    public string Cta { get; set; } = "";
    public string PostedAt { get; set; } = "";
    public string Leads { get; set; } = "";

    public static (string Key, string Label)[] Fields => new (string, string)[]
    {
        ("pregledi",    Lang.T("ads.field.pregledi")),
        ("nepratioci",  Lang.T("ads.field.nepratioci")),
        ("lajkovi",     Lang.T("ads.field.lajkovi")),
        ("komentari",   Lang.T("ads.field.komentari")),
        ("podijeljeno", Lang.T("ads.field.podijeljeno")),
        ("sacuvano",    Lang.T("ads.field.sacuvano")),
        ("posjete",     Lang.T("ads.field.posjete")),
        ("pratioci",    Lang.T("ads.field.pratioci")),
        ("linkovi",     Lang.T("ads.field.linkovi")),
        ("poruke",      Lang.T("ads.field.poruke")),
    };

    public string Get(string key) => key switch
    {
        "pregledi" => Pregledi,
        "nepratioci" => Nepratioci,
        "lajkovi" => Lajkovi,
        "komentari" => Komentari,
        "podijeljeno" => Podijeljeno,
        "sacuvano" => Sacuvano,
        "posjete" => Posjete,
        "pratioci" => Pratioci,
        "linkovi" => Linkovi,
        "poruke" => Poruke,
        _ => ""
    };

    public void Set(string key, string value)
    {
        value = (value ?? "").Trim();
        switch (key)
        {
            case "pregledi": Pregledi = value; break;
            case "nepratioci": Nepratioci = value; break;
            case "lajkovi": Lajkovi = value; break;
            case "komentari": Komentari = value; break;
            case "podijeljeno": Podijeljeno = value; break;
            case "sacuvano": Sacuvano = value; break;
            case "posjete": Posjete = value; break;
            case "pratioci": Pratioci = value; break;
            case "linkovi": Linkovi = value; break;
            case "poruke": Poruke = value; break;
        }
    }

    [JsonIgnore]
    public bool Any => Fields.Any(f => !string.IsNullOrWhiteSpace(Get(f.Key)))
                       || !string.IsNullOrWhiteSpace(Read);

    public static int? Num(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        var digits = new string(s.Where(char.IsDigit).ToArray());
        return digits.Length > 0 && int.TryParse(digits, out var n) ? n : null;
    }

    /// Poruke na 1000 pregleda - jedina brojka po kojoj se oglasi posteno porede.
    public double? PorukeNa1000()
    {
        var p = Num(Poruke); var v = Num(Pregledi);
        if (p == null || v == null || v.Value <= 0) return null;
        return p.Value * 1000.0 / v.Value;
    }
}

public class Ad
{
    public string Date { get; set; } = "";
    public string Name { get; set; } = "";
    public string Caption { get; set; } = "";
    public string Notes { get; set; } = "";
    public AdResults Results { get; set; } = new();

    /// Redni broj iz imena foldera (ad-07-... -> 7). null ako se ne da procitati.
    public int? Number { get; set; }

    /// Postavlja Repository na osnovu reda "OBJAVLJENO DO: ad-NN" u results.md.
    public bool IsPosted { get; set; }

    public string FolderPath { get; set; } = "";
    public string CaptionFile { get; set; } = "";
    public List<string> Images { get; set; } = new();
    public int SlideCount { get; set; }

    [JsonIgnore]
    public string FolderName => Path.GetFileName(FolderPath);
    [JsonIgnore]
    public DateTime? DateParsed => DateTime.TryParse(Date, out var d) ? d : null;

    /// Datum foldera je datum pripreme, ne dokaz da je oglas otisao na profil.
    /// Istina o objavi stoji u results.md, u redu "OBJAVLJENO DO: ad-NN".
    [JsonIgnore]
    public string Stanje
    {
        get
        {
            if (IsPosted) return "objavljen";
            var d = DateParsed;
            if (d != null && d.Value.Date > DateTime.Today) return "zakazan";
            return "nije objavljen";
        }
    }
}
