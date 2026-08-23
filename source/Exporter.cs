using System.Text;

namespace OutreachTracker;

/// Sve sto app pise van svoje baze: SEMA.md (spec za promptove)
/// i izvoz.md (snimak baze u markdownu). Nista od ovoga app ne cita nazad.
public static class Exporter
{
    /// Kratka specifikacija formata, da promptovi imaju prema cemu pisati.
    public static void WriteSchemaDoc(Repository repo)
    {
        var t = """
        # Format podataka — outreach-app\data

        Svaki fajl ima TAČNO JEDNOG pisca. Ne piši u fajlove koje piše aplikacija,
        jer će ih ona prepisati.

        ## Pišu PROMPTOVI, aplikacija samo čita

        ### kandidati.json — nove firme za kontakt
        Aplikacija ih pri pokretanju prebaci u kontakte i doda im ID.
        Firma koju si obrisao u aplikaciji se NE vraća, i ako ostane ovdje.
        Možeš slobodno dopisivati na kraj liste.

        {
          "kandidati": [
            {
              "firma": "Woodmaster",
              "nalog": "@woodmaster_banja_luka",
              "kanal": "Instagram DM",
              "izvor": "lokal.ba",
              "napomena": "11k pratilaca, nema sajt",
              "datum": "2026-08-24"
            }
          ]
        }

        kanal: "Instagram DM" | "Poziv" | "Poziv, pa mejl" | "Poziv, pa Viber" | "Viber" | "Mejl"
        Kanal određuje u koji termin kontakt pada na ekranu Raspored.
        Ako izostaviš kanal, uzima se "Instagram DM". Ako izostaviš datum, uzima se današnji.

        ### poruke.json — tekst poruke po firmi
        Aplikacija je prikaže pored kontakta. Spaja se po nalogu, pa po imenu firme.

        {
          "poruke": [
            {
              "firma": "Woodmaster",
              "nalog": "@woodmaster_banja_luka",
              "kanal": "Instagram DM",
              "datum": "2026-08-24",
              "tekst": "Dobar dan, vidio sam kuhinju koju ste objavili...\n\nDrugi red."
            }
          ]
        }

        ## Piše APLIKACIJA, promptovi samo čitaju

        ### kontakti.json — stanje kontakata
        status: "pripremljeno" | "poslato" | "odgovorio" | "odbio" | "gotovo"
        Datumi su "yyyy-MM-dd". "id" je stalan i ne mijenja se.

        ### oglasi.json — brojke oglasa i stanje objave
        "objavljenoDo" je redni broj do kog su oglasi objavljeni (kao OBJAVLJENO DO: ad-NN).
        Brojke po oglasu: pregledi, nepratioci, lajkovi, komentari, podijeljeno,
        sacuvano, posjete, pratioci, linkovi, poruke, plus slobodan tekst
        read, angle, format, hook, cta, postedAt, leads.

        ### app.json — interno
        Sljedeći ID i spisak ključeva koje je aplikacija već vidjela.
        Ne diraj, tu se pamti šta je obrisano da se ne vrati.

        ## Rezerva
        Dok ne prebaciš promptove, aplikacija i dalje čita:
        outreach\outreach-tracker.md i outreach\poruke\*.md — ali samo ako
        odgovarajućeg zapisa nema u JSON-u. Ne piše u njih.
        """;
        try { File.WriteAllText(Path.Combine(repo.DataDir, "SEMA.md"), t, new UTF8Encoding(false)); }
        catch { }
    }

    /// Na zahtjev: markdown snimak baze, da ga prompt moze procitati.
    /// Pise u outreach-app\data\, ne dira fajlove promptova.
    public static string Markdown(Repository repo)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Outreach — izvoz iz aplikacije");
        sb.AppendLine();
        sb.AppendLine($"Napravljeno: {DateTime.Now:yyyy-MM-dd HH:mm}. Ovo je snimak, ne izvor.");
        sb.AppendLine();
        sb.AppendLine("| Datum pripreme | Firma | Nalog | Kanal | Status | Poslato | Follow-up | Odgovor |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|");
        foreach (var c in repo.Store.Kontakti.OrderBy(x => x.DatePrepared).ThenBy(x => x.Firma))
            sb.AppendLine($"| {E(c.DatePrepared)} | {E(c.Firma)} | {E(c.Nalog)} | {E(c.Kanal)} | " +
                          $"{E(c.Status)} | {E(c.SentDate)} | {E(c.FollowUpSentDate)} | {E(c.Response)} |");

        sb.AppendLine();
        sb.AppendLine($"OBJAVLJENO DO: ad-{(repo.Store.ObjavljenoDo ?? 0):00}");
        sb.AppendLine();
        sb.AppendLine("## Rezultati oglasa");
        sb.AppendLine();
        sb.AppendLine("| Oglas | Pregledi | % nepratilaca | Lajkovi | Komentari | Podijeljeno | Sačuvano | Posjete | Pratioci | Link | DM |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var o in repo.Store.Oglasi.OrderBy(x => x.Number))
        {
            var r = o.Results;
            sb.AppendLine($"| ad-{o.Number:00} | {r.Pregledi} | {r.Nepratioci} | {r.Lajkovi} | {r.Komentari} | " +
                          $"{r.Podijeljeno} | {r.Sacuvano} | {r.Posjete} | {r.Pratioci} | {r.Linkovi} | {r.Poruke} |");
        }

        var path = Path.Combine(repo.DataDir, "izvoz.md");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        return path;

        static string E(string? s) =>
            (s ?? "").Replace("\r", "").Replace("\n", "<br>").Replace("|", "\\|").Trim();
    }
}
