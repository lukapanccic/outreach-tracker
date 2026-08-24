namespace OutreachTracker;

public enum Language { Sr, En }

/// Prevod interfejsa. Sacuvani podaci (status, kanal...) ostaju uvijek na
/// srpskom u fajlovima - ovo prevodi samo ono sto se prikazuje na ekranu.
public static class Lang
{
    public static Language Current { get; private set; } = Load();

    public static void Set(Language lang)
    {
        Current = lang;
        try
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OutreachTracker");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "lang.txt"), lang.ToString());
        }
        catch { }
    }

    static Language Load()
    {
        try
        {
            var p = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OutreachTracker", "lang.txt");
            if (File.Exists(p) && Enum.TryParse<Language>(File.ReadAllText(p).Trim(), out var l)) return l;
        }
        catch { }
        return Language.Sr;
    }

    /// Prevedeni tekst za dati kljuc. Ako fali za engleski, vraca srpski.
    public static string T(string key)
    {
        if (Current == Language.En && En.TryGetValue(key, out var e)) return e;
        return Sr.TryGetValue(key, out var s) ? s : key;
    }

    public static string T(string key, params object[] args) => string.Format(T(key), args);

    // ---------------- podaci koji se cuvaju na srpskom, prikazuju prevedeno ----------------

    public static string StatusDisplay(string canonical) =>
        Sr.ContainsKey("status." + canonical) ? T("status." + canonical) : canonical;

    public static string StatusCanonical(string display)
    {
        foreach (var s in Models_Statuses)
            if (StatusDisplay(s) == display) return s;
        return display;
    }

    public static string KanalDisplay(string canonical) =>
        KanalKeys.TryGetValue(canonical, out var k) ? T(k) : canonical;

    public static string KanalCanonical(string display)
    {
        foreach (var (canon, key) in KanalKeys)
            if (T(key) == display) return canon;
        return display;
    }

    static readonly string[] Models_Statuses = { "pripremljeno", "poslato", "odgovorio", "odbio", "gotovo" };

    static readonly Dictionary<string, string> KanalKeys = new()
    {
        ["Instagram DM"] = "kanal.instagramDm",
        ["Poziv"] = "kanal.poziv",
        ["Poziv, pa mejl"] = "kanal.pozivMejl",
        ["Poziv, pa Viber"] = "kanal.pozivViber",
        ["Viber"] = "kanal.viber",
        ["Mejl"] = "kanal.mejl",
    };

    public static string AdState(string canonical) => T("adstate." + canonical.Replace(" ", "_"));

    public static string SlotLabel(SlotKind kind) => kind switch
    {
        SlotKind.InstagramDM => T("slot.dm"),
        SlotKind.PozivFirma => T("slot.pozivFirma"),
        SlotKind.PozivZanatlija => T("slot.pozivJutro"),
        SlotKind.PozivZanatlijaVece => T("slot.pozivVece"),
        SlotKind.ViberZanatlija => T("slot.viber"),
        _ => ""
    };

    public static string DjelatnostLabel(Djelatnost d) => d switch
    {
        Djelatnost.Salon => T("djelatnost.salon"),
        Djelatnost.Knjigovodstvo => T("djelatnost.knjigovodstvo"),
        Djelatnost.Firma => T("djelatnost.firma"),
        Djelatnost.Zanatlija => T("djelatnost.zanatlija"),
        Djelatnost.Auto => T("djelatnost.auto"),
        _ => ""
    };

    // ---------------- rjecnik ----------------

    static readonly Dictionary<string, string> Sr = new()
    {
        // app / shell
        ["app.title"] = "Outreach Tracker",
        ["nav.raspored"] = "Raspored",
        ["nav.pregled"] = "Pregled",
        ["nav.kontakti"] = "Kontakti",
        ["nav.oglasi"] = "Oglasi",
        ["brand.title"] = "Outreach",
        ["brand.sub"] = "tracker",
        ["footer.refresh"] = "Osvježi iz fajlova",
        ["footer.lang"] = "English",
        ["footer.themeDark"] = "Tamna tema",
        ["footer.themeLight"] = "Svijetla tema",
        ["footer.counts"] = "{0} kontakata · {1} oglasa",
        ["statusbar.undo"] = "Poništi (Ctrl+Z)",
        ["status.nothingToUndo"] = "Nema šta da se poništi.",
        ["status.undone"] = "Poništeno: {0}",
        ["status.undoHint"] = "     ·     Ctrl+Z poništava",
        ["dialog.cannotWriteDb"] = "Ne mogu upisati u bazu:\n\n{0}",
        ["dialog.cannotUndo"] = "Ne mogu poništiti:\n{0}",
        ["dialog.cannotOpen"] = "Ne mogu otvoriti:\n{0}",
        ["dialog.exportFailed"] = "Izvoz nije uspio:\n{0}",
        ["status.exported"] = "Izvezeno u {0}",
        ["status.imported"] = "Pokupljeno {0} novih kontakata iz outreach-tracker.md.",
        ["migration.note.suffix"] =
            "\n\nOd sada aplikacija čuva svoje podatke u:\n{0}\n\noutreach-tracker.md i results.md se od sada samo čitaju — možeš slobodno mijenjati promptove.",
        ["error.generic"] = "Greška: {0}",
        ["migration.migrated"] = "Podaci prebačeni u JSON: {0}.",
        ["migration.emptyDb"] = "Napravljena prazna baza.",
        ["migration.report"] = "{0} kontakata, {1} oglasa sa brojkama, {2} poruka",
        ["migration.report.published"] = ", stanje objave",

        // Raspored
        ["today.title"] = "Raspored",
        ["today.refresh"] = "Osvježi",
        ["today.empty"] = "  Nema nikoga u redu — svi kontakti su obrađeni.",
        ["today.summary"] = "  {0} na redu danas  ·  {1} ukupno u redu  ·  {2}",
        ["today.emptyCard"] = "Red je prazan.\n\nDodaj kontakte na ekranu Kontakti pa će se ovdje\nsami rasporediti po terminima.",
        ["today.inQueueWithTarget"] = "{0} u redu  ·  cilj {1}",
        ["today.inQueue"] = "{0} u redu",
        ["today.now"] = "SADA",
        ["today.actionReminder"] = "Podsjetnik",
        ["today.actionCall"] = "Nazovi",
        ["today.actionMessage"] = "Pošalji poruku",
        ["today.btnReminderSent"] = "Podsjetnik poslat",
        ["today.btnDone"] = "Uradio",
        ["today.why"] = "poslato prije {0} dana, bez odgovora",
        ["day.today"] = "danas",
        ["day.tomorrow"] = "sutra",
        ["day.sun"] = "u nedjelju",
        ["day.mon"] = "u ponedjeljak",
        ["day.tue"] = "u utorak",
        ["day.wed"] = "u srijedu",
        ["day.thu"] = "u četvrtak",
        ["day.fri"] = "u petak",
        ["day.sat"] = "u subotu",

        // slotovi / djelatnosti
        ["slot.dm"] = "Instagram poruke",
        ["slot.pozivFirma"] = "Pozivi firmama i agencijama",
        ["slot.pozivJutro"] = "Pozivi zanatlijama",
        ["slot.pozivVece"] = "Pozivi zanatlijama (druga prilika)",
        ["slot.viber"] = "Viber majstorima",
        ["djelatnost.salon"] = "salon",
        ["djelatnost.knjigovodstvo"] = "knjigovodstvo",
        ["djelatnost.firma"] = "firma / agencija",
        ["djelatnost.zanatlija"] = "zanatlija",
        ["djelatnost.auto"] = "auto servis",

        // Pregled
        ["dash.title"] = "Pregled",
        ["dash.openFolder"] = "Otvori folder",
        ["dash.exportMd"] = "Izvezi u markdown",
        ["dash.changeFolder"] = "Promijeni folder…",
        ["dash.sentToday"] = "Poslato danas",
        ["dash.last7Days"] = "Zadnjih 7 dana",
        ["dash.responseRate"] = "Stopa odgovora",
        ["dash.followUpToday"] = "Follow-up danas",
        ["dash.goalPerDay"] = "cilj {0} / dan",
        ["dash.goalPerWeek"] = "cilj ~{0} / sedmica",
        ["dash.ofSent"] = "{0} od {1} poslatih",
        ["dash.allClear"] = "sve čisto",
        ["dash.waitingReminder"] = "čekaju podsjetnik",
        ["dash.dueToday"] = "Treba follow-up danas",
        ["dash.stalePrepared"] = "Pripremljeno, još nije poslato",
        ["dash.noneWaitingReminder"] = "Niko ne čeka podsjetnik.",
        ["dash.noneStale"] = "Nema pripremljenih poruka na čekanju.",
        ["dash.daysSuffix"] = " dana",
        ["dash.ads.total"] = "Oglasi:  {0} ukupno  ·  {1} objavljeno",
        ["dash.ads.upTo"] = " (do ad-{0:00})",
        ["dash.ads.waiting"] = "  ·  {0} čeka objavu",
        ["dash.ads.withStats"] = "  ·  {0} sa upisanim brojkama",
        ["dash.ads.dms"] = "  ·  {0} poruka iz oglasa",

        // Kontakti
        ["contacts.title"] = "Kontakti",
        ["contacts.delete"] = "Obriši",
        ["contacts.openMessage"] = "Otvori poruku",
        ["contacts.followUpSent"] = "Follow-up poslat",
        ["contacts.sentToday"] = "Poslato danas",
        ["contacts.edit"] = "Uredi",
        ["contacts.add"] = "+  Dodaj kontakt",
        ["contacts.filterAll"] = "Svi kontakti",
        ["contacts.filterDue"] = "Treba follow-up",
        ["contacts.searchPlaceholder"] = "Pretraga firme ili naloga…",
        ["contacts.col.firma"] = "Firma",
        ["contacts.col.nalog"] = "Nalog",
        ["contacts.col.kanal"] = "Kanal",
        ["contacts.col.status"] = "Status",
        ["contacts.col.poslato"] = "Poslato",
        ["contacts.col.ceka"] = "Čeka",
        ["contacts.col.odgovor"] = "Odgovor",
        ["contacts.message.title"] = "Poruka",
        ["contacts.message.pick"] = "Izaberi kontakt sa lijeve strane.",
        ["contacts.message.error"] = "(greška: {0})",
        ["contacts.pickInTable"] = "Izaberi kontakt u tabeli.",
        ["contacts.noLongerExists"] = "Taj kontakt više ne postoji u bazi.",
        ["contacts.firmaRequired"] = "Firma je obavezna.",
        ["contacts.alreadyExists.title"] = "Već postoji",
        ["contacts.alreadyExists.msg"] = "\"{0}\" sa istim nalogom već stoji u tabeli.\n\nSvejedno dodati još jedan red?",
        ["contacts.alreadyExists.ok"] = "Dodaj",
        ["contacts.added"] = "Dodat kontakt: {0}",
        ["contacts.saved"] = "Sačuvano: {0}",
        ["contacts.delete.title"] = "Brisanje kontakta",
        ["contacts.delete.msg"] = "Obrisati \"{0}\" iz baze?\n\nPoruke u folderu poruke\\ ostaju netaknute.\nMožeš poništiti sa Ctrl+Z.",
        ["contacts.delete.ok"] = "Obriši",
        ["contacts.deleted"] = "Obrisan kontakt: {0}",
        ["contacts.alreadySent.title"] = "Već je poslato",
        ["contacts.alreadySent.msg"] = "\"{0}\" je već označeno kao poslato {1}.\n\nPromijeniti datum na danas?",
        ["contacts.alreadySent.ok"] = "Promijeni",
        ["contacts.checkStatus.title"] = "Provjeri kontakt",
        ["contacts.checkStatus.msg"] = "\"{0}\" ima status \"{1}\".\n\nStvarno vratiti na \"{2}\" sa datumom danas?",
        ["contacts.checkStatus.ok"] = "Da, označi",
        ["contacts.sentToday.title"] = "Poslato danas",
        ["contacts.sentToday.msg"] = "Označiti \"{0}\" ({1}) kao poslato danas?",
        ["contacts.sentToday.ok"] = "Označi",
        ["contacts.markedSent"] = "Označeno poslato: {0}",
        ["contacts.notSentStatus"] = "\"{0}\" ima status \"{1}\".\nFollow-up se bilježi samo za poslate poruke.",
        ["contacts.followUp.title"] = "Follow-up poslat",
        ["contacts.followUp.msg"] = "Zabilježiti da si danas poslao podsjetnik za \"{0}\"?\n\nPoslije toga taj kontakt više neće iskakati u listi za follow-up.",
        ["contacts.followUp.ok"] = "Zabilježi",
        ["contacts.followUp.done"] = "Zabilježen follow-up: {0}",
        ["contacts.noMessageFile"] = "Nema poruke vezane za ovaj kontakt.",
        ["contacts.fileMissing"] = "Fajl ne postoji:\n{0}",

        // Oglasi
        ["ads.title"] = "Oglasi",
        ["ads.markPosted"] = "Označi objavljenim",
        ["ads.unmarkPosted"] = "Poništi objavu",
        ["ads.openFolder"] = "Otvori folder",
        ["ads.newAd"] = "+  Novi oglas",
        ["ads.col.datum"] = "Datum",
        ["ads.col.oglas"] = "Oglas",
        ["ads.col.stanje"] = "Stanje",
        ["ads.col.pregledi"] = "Pregledi",
        ["ads.col.neprat"] = "% NP",
        ["ads.col.dm"] = "DM",
        ["ads.results"] = "Rezultati",
        ["ads.caption"] = "Caption",
        ["ads.pickInTable"] = "Izaberi oglas u tabeli.",
        ["ads.pickAd"] = "Izaberi oglas.",
        ["ads.unsavedChanges.title"] = "Neupisane izmjene",
        ["ads.unsavedChanges.msg"] = "Imaš izmijenjen {0} za \"{1}\" bez upisa.\n\nSačuvati prije prelaska?",
        ["ads.unsavedChanges.ok"] = "Sačuvaj",
        ["ads.unsavedChanges.both"] = "brojke i caption",
        ["ads.unsavedChanges.results"] = "brojke",
        ["ads.unsavedChanges.caption"] = "caption",
        ["ads.defaultTitle"] = "Rezultati",
        ["ads.pickFromTable"] = "Izaberi oglas iz tabele.",
        ["ads.numberUnreadable"] = "Broj oglasa se ne može pročitati iz imena foldera",
        ["ads.notPublishedYet"] = "objava još nije zabilježena",
        ["ads.publishedUpTo"] = "objavljeno do ad-{0:00}",
        ["ads.published"] = "Objavljen  ·  {0}",
        ["ads.scheduledFor"] = "Zakazan za {0}  ·  {1}",
        ["ads.notPublished"] = "Nije objavljen  ·  {0}",
        ["ads.dmPer1000"] = "{0:0.0} poruka na 1000 pregleda",
        ["ads.percentNonFollowers"] = "{0}% pregleda od nepratilaca",
        ["ads.noPngInFolder"] = "nema .png u folderu",
        ["ads.slideError"] = "greška: {0}",
        ["ads.slideCounter"] = "{0} / {1}   ·   {2}",
        ["ads.numberUnreadable2"] = "Iz imena \"{0}\" ne mogu pročitati redni broj oglasa.\nFolder treba da počinje sa ad-NN- da bi se uklopio u results.md.",
        ["ads.markPublished.q"] = "Označiti \"{0}\" kao objavljen?\n\n",
        ["ads.unmarkPublished.q"] = "Skinuti oznaku objave sa \"{0}\"?\n\n",
        ["ads.newState"] = "Novo stanje:  objavljeno do ad-{0:00}\n",
        ["ads.alsoMarks"] = "\nOvo ujedno označava objavljenim i: {0}.",
        ["ads.alsoUnmarks"] = "\nOvo ujedno skida oznaku sa: {0}.",
        ["ads.published.title"] = "Objavljen oglas",
        ["ads.unpublish.title"] = "Poništi objavu",
        ["ads.markOk"] = "Označi",
        ["ads.unmarkOk"] = "Skini oznaku",
        ["ads.publishedUpToStatus"] = "Objavljeno do ad-{0:00}",
        ["ads.revertedTo"] = "Vraćeno na ad-{0:00}",
        ["ads.savedCaption"] = "Sačuvan caption: {0}",
        ["ads.nameRequired"] = "Naziv je obavezan.",
        ["ads.folderCreated"] = "Napravljen folder: {0}",
        ["ads.cannotCreateFolder"] = "Ne mogu napraviti folder:\n{0}",
        ["ads.cannotWriteCaption"] = "Ne mogu upisati caption:\n{0}",
        ["ads.cannotWrite"] = "Ne mogu upisati:\n{0}",
        ["ads.saveCaption"] = "Sačuvaj caption",
        ["ads.saveCaptionDirty"] = "Sačuvaj caption  •",
        ["ads.captionHint"] = "Piše u *-caption.txt u folderu oglasa.",
        ["ads.notes"] = "Bilješke",
        ["ads.saveResults"] = "Sačuvaj rezultate",
        ["ads.saveResultsDirty"] = "Sačuvaj rezultate  •",
        ["ads.clear"] = "Isprazni",
        ["ads.cleared"] = "Polja ispražnjena — pritisni „Sačuvaj rezultate“ da se to upiše u fajl.",
        ["ads.savedResults"] = "Sačuvani rezultati: {0}",
        ["ads.field.pregledi"] = "Pregledi",
        ["ads.field.nepratioci"] = "Od nepratilaca %",
        ["ads.field.lajkovi"] = "Lajkovi",
        ["ads.field.komentari"] = "Komentari",
        ["ads.field.podijeljeno"] = "Podijeljeno",
        ["ads.field.sacuvano"] = "Sačuvano",
        ["ads.field.posjete"] = "Posjete profilu",
        ["ads.field.pratioci"] = "Novi pratioci",
        ["ads.field.linkovi"] = "Klikovi na link",
        ["ads.field.poruke"] = "Poruke (DM)",
        ["adstate.objavljen"] = "objavljen",
        ["adstate.zakazan"] = "zakazan",
        ["adstate.nije_objavljen"] = "nije objavljen",

        // status / kanal (prikaz)
        ["status.pripremljeno"] = "pripremljeno",
        ["status.poslato"] = "poslato",
        ["status.odgovorio"] = "odgovorio",
        ["status.odbio"] = "odbio",
        ["status.gotovo"] = "gotovo",
        ["kanal.instagramDm"] = "Instagram DM",
        ["kanal.poziv"] = "Poziv",
        ["kanal.pozivMejl"] = "Poziv, pa mejl",
        ["kanal.pozivViber"] = "Poziv, pa Viber",
        ["kanal.viber"] = "Viber",
        ["kanal.mejl"] = "Mejl",

        // dijalozi za unos
        ["form.newContact"] = "Novi kontakt",
        ["form.editContact"] = "Uredi kontakt",
        ["form.newAd"] = "Novi oglas",
        ["form.editAd"] = "Uredi oglas",
        ["form.save"] = "Sačuvaj",
        ["form.cancel"] = "Otkaži",
        ["field.datePrepared"] = "Datum pripreme",
        ["field.firma"] = "Firma",
        ["field.nalog"] = "Nalog / kontakt",
        ["field.kanal"] = "Kanal",
        ["field.status"] = "Status",
        ["field.sent"] = "Poslato",
        ["field.followUpSent"] = "Follow-up poslat",
        ["field.response"] = "Odgovor",
        ["field.messageFile"] = "Poruka (fajl)",
        ["field.date"] = "Datum",
        ["field.adName"] = "Naziv (ad-NN-slug)",
        ["field.caption"] = "Caption",
        ["field.notesResults"] = "Bilješke / rezultati",
        ["field.folder"] = "Folder",
    };

    static readonly Dictionary<string, string> En = new()
    {
        ["app.title"] = "Outreach Tracker",
        ["nav.raspored"] = "Today",
        ["nav.pregled"] = "Overview",
        ["nav.kontakti"] = "Contacts",
        ["nav.oglasi"] = "Ads",
        ["brand.title"] = "Outreach",
        ["brand.sub"] = "tracker",
        ["footer.refresh"] = "Refresh from files",
        ["footer.lang"] = "Srpski",
        ["footer.themeDark"] = "Dark theme",
        ["footer.themeLight"] = "Light theme",
        ["footer.counts"] = "{0} contacts · {1} ads",
        ["statusbar.undo"] = "Undo (Ctrl+Z)",
        ["status.nothingToUndo"] = "Nothing to undo.",
        ["status.undone"] = "Undone: {0}",
        ["status.undoHint"] = "     ·     Ctrl+Z undoes",
        ["dialog.cannotWriteDb"] = "Can't write to the database:\n\n{0}",
        ["dialog.cannotUndo"] = "Can't undo:\n{0}",
        ["dialog.cannotOpen"] = "Can't open:\n{0}",
        ["dialog.exportFailed"] = "Export failed:\n{0}",
        ["status.exported"] = "Exported to {0}",
        ["status.imported"] = "Picked up {0} new contacts from outreach-tracker.md.",
        ["migration.note.suffix"] =
            "\n\nFrom now on the app stores its data in:\n{0}\n\noutreach-tracker.md and results.md are now read-only — feel free to edit the prompts.",
        ["error.generic"] = "Error: {0}",
        ["migration.migrated"] = "Data migrated to JSON: {0}.",
        ["migration.emptyDb"] = "Created an empty database.",
        ["migration.report"] = "{0} contacts, {1} ads with stats, {2} messages",
        ["migration.report.published"] = ", publish state",

        // Today
        ["today.title"] = "Today",
        ["today.refresh"] = "Refresh",
        ["today.empty"] = "  Nobody in the queue — every contact is handled.",
        ["today.summary"] = "  {0} up today  ·  {1} in the queue total  ·  {2}",
        ["today.emptyCard"] = "The queue is empty.\n\nAdd contacts on the Contacts screen and they'll\nbe scheduled here automatically.",
        ["today.inQueueWithTarget"] = "{0} in queue  ·  goal {1}",
        ["today.inQueue"] = "{0} in queue",
        ["today.now"] = "NOW",
        ["today.actionReminder"] = "Reminder",
        ["today.actionCall"] = "Call",
        ["today.actionMessage"] = "Send message",
        ["today.btnReminderSent"] = "Reminder sent",
        ["today.btnDone"] = "Done",
        ["today.why"] = "sent {0} days ago, no reply",
        ["day.today"] = "today",
        ["day.tomorrow"] = "tomorrow",
        ["day.sun"] = "on Sunday",
        ["day.mon"] = "on Monday",
        ["day.tue"] = "on Tuesday",
        ["day.wed"] = "on Wednesday",
        ["day.thu"] = "on Thursday",
        ["day.fri"] = "on Friday",
        ["day.sat"] = "on Saturday",

        ["slot.dm"] = "Instagram messages",
        ["slot.pozivFirma"] = "Calls to companies & agencies",
        ["slot.pozivJutro"] = "Calls to tradespeople",
        ["slot.pozivVece"] = "Calls to tradespeople (second window)",
        ["slot.viber"] = "Viber to tradespeople",
        ["djelatnost.salon"] = "salon",
        ["djelatnost.knjigovodstvo"] = "accounting firm",
        ["djelatnost.firma"] = "company / agency",
        ["djelatnost.zanatlija"] = "tradesperson",
        ["djelatnost.auto"] = "auto shop",

        // Overview
        ["dash.title"] = "Overview",
        ["dash.openFolder"] = "Open folder",
        ["dash.exportMd"] = "Export to markdown",
        ["dash.changeFolder"] = "Change folder…",
        ["dash.sentToday"] = "Sent today",
        ["dash.last7Days"] = "Last 7 days",
        ["dash.responseRate"] = "Response rate",
        ["dash.followUpToday"] = "Follow-up today",
        ["dash.goalPerDay"] = "goal {0} / day",
        ["dash.goalPerWeek"] = "goal ~{0} / week",
        ["dash.ofSent"] = "{0} of {1} sent",
        ["dash.allClear"] = "all clear",
        ["dash.waitingReminder"] = "waiting for reminder",
        ["dash.dueToday"] = "Needs follow-up today",
        ["dash.stalePrepared"] = "Prepared, not sent yet",
        ["dash.noneWaitingReminder"] = "No one is waiting for a reminder.",
        ["dash.noneStale"] = "No prepared messages waiting.",
        ["dash.daysSuffix"] = " days",
        ["dash.ads.total"] = "Ads:  {0} total  ·  {1} published",
        ["dash.ads.upTo"] = " (up to ad-{0:00})",
        ["dash.ads.waiting"] = "  ·  {0} waiting to publish",
        ["dash.ads.withStats"] = "  ·  {0} with recorded stats",
        ["dash.ads.dms"] = "  ·  {0} DMs from ads",

        // Contacts
        ["contacts.title"] = "Contacts",
        ["contacts.delete"] = "Delete",
        ["contacts.openMessage"] = "Open message",
        ["contacts.followUpSent"] = "Follow-up sent",
        ["contacts.sentToday"] = "Sent today",
        ["contacts.edit"] = "Edit",
        ["contacts.add"] = "+  Add contact",
        ["contacts.filterAll"] = "All contacts",
        ["contacts.filterDue"] = "Needs follow-up",
        ["contacts.searchPlaceholder"] = "Search company or account…",
        ["contacts.col.firma"] = "Company",
        ["contacts.col.nalog"] = "Account",
        ["contacts.col.kanal"] = "Channel",
        ["contacts.col.status"] = "Status",
        ["contacts.col.poslato"] = "Sent",
        ["contacts.col.ceka"] = "Waiting",
        ["contacts.col.odgovor"] = "Reply",
        ["contacts.message.title"] = "Message",
        ["contacts.message.pick"] = "Pick a contact on the left.",
        ["contacts.message.error"] = "(error: {0})",
        ["contacts.pickInTable"] = "Pick a contact in the table.",
        ["contacts.noLongerExists"] = "That contact no longer exists in the database.",
        ["contacts.firmaRequired"] = "Company is required.",
        ["contacts.alreadyExists.title"] = "Already exists",
        ["contacts.alreadyExists.msg"] = "\"{0}\" with the same account is already in the table.\n\nAdd another row anyway?",
        ["contacts.alreadyExists.ok"] = "Add",
        ["contacts.added"] = "Added contact: {0}",
        ["contacts.saved"] = "Saved: {0}",
        ["contacts.delete.title"] = "Delete contact",
        ["contacts.delete.msg"] = "Delete \"{0}\" from the database?\n\nMessages in the poruke\\ folder are left untouched.\nYou can undo with Ctrl+Z.",
        ["contacts.delete.ok"] = "Delete",
        ["contacts.deleted"] = "Deleted contact: {0}",
        ["contacts.alreadySent.title"] = "Already sent",
        ["contacts.alreadySent.msg"] = "\"{0}\" is already marked as sent {1}.\n\nChange the date to today?",
        ["contacts.alreadySent.ok"] = "Change",
        ["contacts.checkStatus.title"] = "Check contact",
        ["contacts.checkStatus.msg"] = "\"{0}\" has status \"{1}\".\n\nReally revert it to \"{2}\" with today's date?",
        ["contacts.checkStatus.ok"] = "Yes, mark it",
        ["contacts.sentToday.title"] = "Sent today",
        ["contacts.sentToday.msg"] = "Mark \"{0}\" ({1}) as sent today?",
        ["contacts.sentToday.ok"] = "Mark",
        ["contacts.markedSent"] = "Marked sent: {0}",
        ["contacts.notSentStatus"] = "\"{0}\" has status \"{1}\".\nFollow-up is only tracked for sent messages.",
        ["contacts.followUp.title"] = "Follow-up sent",
        ["contacts.followUp.msg"] = "Record that you sent a reminder to \"{0}\" today?\n\nAfter this the contact won't show up in the follow-up list any more.",
        ["contacts.followUp.ok"] = "Record it",
        ["contacts.followUp.done"] = "Follow-up recorded: {0}",
        ["contacts.noMessageFile"] = "No message file linked to this contact.",
        ["contacts.fileMissing"] = "File doesn't exist:\n{0}",

        // Ads
        ["ads.title"] = "Ads",
        ["ads.markPosted"] = "Mark as published",
        ["ads.unmarkPosted"] = "Unmark published",
        ["ads.openFolder"] = "Open folder",
        ["ads.newAd"] = "+  New ad",
        ["ads.col.datum"] = "Date",
        ["ads.col.oglas"] = "Ad",
        ["ads.col.stanje"] = "State",
        ["ads.col.pregledi"] = "Views",
        ["ads.col.neprat"] = "% NF",
        ["ads.col.dm"] = "DM",
        ["ads.results"] = "Results",
        ["ads.caption"] = "Caption",
        ["ads.pickInTable"] = "Pick an ad in the table.",
        ["ads.pickAd"] = "Pick an ad.",
        ["ads.unsavedChanges.title"] = "Unsaved changes",
        ["ads.unsavedChanges.msg"] = "You have unsaved {0} for \"{1}\".\n\nSave before switching?",
        ["ads.unsavedChanges.ok"] = "Save",
        ["ads.unsavedChanges.both"] = "results and caption",
        ["ads.unsavedChanges.results"] = "results",
        ["ads.unsavedChanges.caption"] = "caption",
        ["ads.defaultTitle"] = "Results",
        ["ads.pickFromTable"] = "Pick an ad from the table.",
        ["ads.numberUnreadable"] = "Can't read the ad number from the folder name",
        ["ads.notPublishedYet"] = "no publish state recorded yet",
        ["ads.publishedUpTo"] = "published up to ad-{0:00}",
        ["ads.published"] = "Published  ·  {0}",
        ["ads.scheduledFor"] = "Scheduled for {0}  ·  {1}",
        ["ads.notPublished"] = "Not published  ·  {0}",
        ["ads.dmPer1000"] = "{0:0.0} messages per 1000 views",
        ["ads.percentNonFollowers"] = "{0}% of views from non-followers",
        ["ads.noPngInFolder"] = "no .png files in the folder",
        ["ads.slideError"] = "error: {0}",
        ["ads.slideCounter"] = "{0} / {1}   ·   {2}",
        ["ads.numberUnreadable2"] = "Can't read the ad number from the name \"{0}\".\nThe folder should start with ad-NN- to line up with results.md.",
        ["ads.markPublished.q"] = "Mark \"{0}\" as published?\n\n",
        ["ads.unmarkPublished.q"] = "Remove the published mark from \"{0}\"?\n\n",
        ["ads.newState"] = "New state:  published up to ad-{0:00}\n",
        ["ads.alsoMarks"] = "\nThis also marks as published: {0}.",
        ["ads.alsoUnmarks"] = "\nThis also unmarks: {0}.",
        ["ads.published.title"] = "Published ad",
        ["ads.unpublish.title"] = "Unmark published",
        ["ads.markOk"] = "Mark",
        ["ads.unmarkOk"] = "Unmark",
        ["ads.publishedUpToStatus"] = "Published up to ad-{0:00}",
        ["ads.revertedTo"] = "Reverted to ad-{0:00}",
        ["ads.savedCaption"] = "Saved caption: {0}",
        ["ads.nameRequired"] = "Name is required.",
        ["ads.folderCreated"] = "Folder created: {0}",
        ["ads.cannotCreateFolder"] = "Can't create folder:\n{0}",
        ["ads.cannotWriteCaption"] = "Can't write caption:\n{0}",
        ["ads.cannotWrite"] = "Can't write:\n{0}",
        ["ads.saveCaption"] = "Save caption",
        ["ads.saveCaptionDirty"] = "Save caption  •",
        ["ads.captionHint"] = "Writes to *-caption.txt in the ad's folder.",
        ["ads.notes"] = "Notes",
        ["ads.saveResults"] = "Save results",
        ["ads.saveResultsDirty"] = "Save results  •",
        ["ads.clear"] = "Clear",
        ["ads.cleared"] = "Fields cleared — press \"Save results\" to write that to the file.",
        ["ads.savedResults"] = "Saved results: {0}",
        ["ads.field.pregledi"] = "Views",
        ["ads.field.nepratioci"] = "From non-followers %",
        ["ads.field.lajkovi"] = "Likes",
        ["ads.field.komentari"] = "Comments",
        ["ads.field.podijeljeno"] = "Shares",
        ["ads.field.sacuvano"] = "Saves",
        ["ads.field.posjete"] = "Profile visits",
        ["ads.field.pratioci"] = "New follows",
        ["ads.field.linkovi"] = "Link taps",
        ["ads.field.poruke"] = "DMs",
        ["adstate.objavljen"] = "published",
        ["adstate.zakazan"] = "scheduled",
        ["adstate.nije_objavljen"] = "not published",

        ["status.pripremljeno"] = "prepared",
        ["status.poslato"] = "sent",
        ["status.odgovorio"] = "replied",
        ["status.odbio"] = "declined",
        ["status.gotovo"] = "done",
        ["kanal.instagramDm"] = "Instagram DM",
        ["kanal.poziv"] = "Call",
        ["kanal.pozivMejl"] = "Call, then email",
        ["kanal.pozivViber"] = "Call, then Viber",
        ["kanal.viber"] = "Viber",
        ["kanal.mejl"] = "Email",

        ["form.newContact"] = "New contact",
        ["form.editContact"] = "Edit contact",
        ["form.newAd"] = "New ad",
        ["form.editAd"] = "Edit ad",
        ["form.save"] = "Save",
        ["form.cancel"] = "Cancel",
        ["field.datePrepared"] = "Date prepared",
        ["field.firma"] = "Company",
        ["field.nalog"] = "Account / contact",
        ["field.kanal"] = "Channel",
        ["field.status"] = "Status",
        ["field.sent"] = "Sent",
        ["field.followUpSent"] = "Follow-up sent",
        ["field.response"] = "Reply",
        ["field.messageFile"] = "Message (file)",
        ["field.date"] = "Date",
        ["field.adName"] = "Name (ad-NN-slug)",
        ["field.caption"] = "Caption",
        ["field.notesResults"] = "Notes / results",
        ["field.folder"] = "Folder",
    };
}
