namespace OutreachTracker;

public enum Djelatnost { Salon, Knjigovodstvo, Firma, Zanatlija, Auto, Nepoznato }

public enum SlotKind { PozivZanatlija, PozivFirma, ViberZanatlija, InstagramDM, PozivZanatlijaVece }

public class Slot
{
    public SlotKind Kind { get; init; }
    public TimeSpan From { get; init; }
    public TimeSpan To { get; init; }
    public int Target { get; init; }          // koliko ih dnevno planiras u ovom terminu

    public string Label => Lang.SlotLabel(Kind);
    public string Vrijeme => $"{From:hh\\:mm} – {To:hh\\:mm}";
}

public class PlanItem
{
    public Contact C { get; init; } = new();
    public Slot Slot { get; init; } = new();
    public DateTime Day { get; init; }
    public bool IsFollowUp { get; init; }
    public string Why { get; init; } = "";

    public string Akcija => IsFollowUp ? Lang.T("today.actionReminder") : C.Kanal.ToLowerInvariant().Contains("poziv")
        ? Lang.T("today.actionCall") : Lang.T("today.actionMessage");
}

/// Raspored po pravilima iz outreach-pristup.md:
/// Instagram 19-21h, poziv firmi uto-cet 9-11h, poziv zanatliji 8-9h ili poslije 17h,
/// frizerski salon nikad subotom, knjigovodstvo ne prvog i zadnjeg u mjesecu.
public static class Scheduler
{
    public static readonly Slot DM = new()
    { Kind = SlotKind.InstagramDM, From = new(19, 0, 0), To = new(21, 0, 0), Target = 5 };

    public static readonly Slot PozivFirma = new()
    { Kind = SlotKind.PozivFirma, From = new(9, 0, 0), To = new(11, 0, 0), Target = 3 };

    public static readonly Slot PozivJutro = new()
    { Kind = SlotKind.PozivZanatlija, From = new(8, 0, 0), To = new(9, 0, 0), Target = 3 };

    public static readonly Slot PozivVece = new()
    { Kind = SlotKind.PozivZanatlijaVece, From = new(17, 0, 0), To = new(19, 0, 0), Target = 0 };

    public static readonly Slot Viber = new()
    { Kind = SlotKind.ViberZanatlija, From = new(17, 0, 0), To = new(19, 0, 0), Target = 2 };

    public static readonly Slot[] AllSlots = { PozivJutro, PozivFirma, PozivVece, Viber, DM };

    static readonly string[] SalonRijeci =
    { "frizer", "salon", "kozmet", "beauty", "nokt", "sminka", "šminka", "estetik", "spa" };

    static readonly string[] KnjigovodstvoRijeci =
    { "knjigovod", "racunovod", "računovod", "revizij", "audit", "saldo", "biro" };

    static readonly string[] FirmaRijeci =
    { "agencij", "nekretnin", "advokat", "notar", "ordinacij", "osiguranj", "d.o.o", "doo" };

    static readonly string[] ZanatlijaRijeci =
    { "stolar", "namjestaj", "namještaj", "keramik", "gradnja", "gradjevin", "građevin", "neimar",
      "vodoinstal", "elektro", "moler", "krov", "enterijer", "adaptacij", "bravar", "limar",
      "parket", "fasad", "izolacij", "montaz", "montaž", "pvc", "alu" };

    static readonly string[] AutoRijeci =
    { "autoserv", "auto ", "detailing", "vulkaniz", "gume", "servis vozila" };

    public static Djelatnost Klasifikuj(string firma)
    {
        var f = Repository.Strip(firma ?? "");
        if (f.Length == 0) return Djelatnost.Nepoznato;

        // knjigovodstvo prije opsteg "firma", salon prije svega jer "studio"/"salon"
        if (KnjigovodstvoRijeci.Any(w => f.Contains(Repository.Strip(w)))) return Djelatnost.Knjigovodstvo;
        if (SalonRijeci.Any(w => f.Contains(Repository.Strip(w)))) return Djelatnost.Salon;
        if (ZanatlijaRijeci.Any(w => f.Contains(Repository.Strip(w)))) return Djelatnost.Zanatlija;
        if (AutoRijeci.Any(w => f.Contains(Repository.Strip(w)))) return Djelatnost.Auto;
        if (FirmaRijeci.Any(w => f.Contains(Repository.Strip(w)))) return Djelatnost.Firma;
        return Djelatnost.Nepoznato;
    }

    static Slot SlotZa(Contact c, Djelatnost d)
    {
        var k = Repository.Strip(c.Kanal);

        if (k.Contains("instagram")) return DM;

        // "Poziv, pa Viber" znaci PRVO poziv - zato poziv ide prije vibera
        if (k.Contains("poziv"))
            return d is Djelatnost.Firma or Djelatnost.Knjigovodstvo or Djelatnost.Salon
                ? PozivFirma
                : PozivJutro;

        if (k.Contains("viber")) return Viber;

        // sve ostalo (mejl bez poziva, prazno) tretiramo kao poruku uvece
        return DM;
    }

    /// Da li se tog dana smije raditi ta radnja.
    static bool DanValja(DateTime day, Slot slot, Djelatnost d)
    {
        var dow = day.DayOfWeek;

        // Vikendom se ne radi outreach - ni pozivi, ni poruke.
        if (dow is DayOfWeek.Saturday or DayOfWeek.Sunday) return false;

        // Knjigovodstvo: ne prvog i ne zadnjeg u mjesecu, tada predaju obracune.
        if (d == Djelatnost.Knjigovodstvo &&
            (day.Day == 1 || day.Day == DateTime.DaysInMonth(day.Year, day.Month))) return false;

        switch (slot.Kind)
        {
            case SlotKind.PozivFirma:
                // utorak do cetvrtak, 9-11h
                return dow is DayOfWeek.Tuesday or DayOfWeek.Wednesday or DayOfWeek.Thursday;

            case SlotKind.PozivZanatlija:
            case SlotKind.PozivZanatlijaVece:
            case SlotKind.ViberZanatlija:
                // nikad petak poslije 14h - popodnevni termin u petak otpada
                if (dow == DayOfWeek.Friday && slot.From >= new TimeSpan(14, 0, 0)) return false;
                return true;

            case SlotKind.InstagramDM:
                return true;   // radnim danima uvece

            default:
                return true;
        }
    }

    /// Prvi dan od 'from' kad se ta radnja smije uraditi.
    static DateTime PrviValjanDan(DateTime from, Slot slot, Djelatnost d)
    {
        for (int i = 0; i < 21; i++)
        {
            var day = from.Date.AddDays(i);
            if (DanValja(day, slot, d)) return day;
        }
        return from.Date;
    }

    /// Ko je na redu, poredano po vremenu. Racuna i da je termin danas vec prosao.
    public static List<PlanItem> Plan(IEnumerable<Contact> contacts, DateTime now)
    {
        var list = new List<PlanItem>();

        foreach (var c in contacts)
        {
            bool prvi = c.Status == "pripremljeno";
            bool fu = c.IsFollowUpDue();
            if (!prvi && !fu) continue;

            var d = Klasifikuj(c.Firma);
            var slot = SlotZa(c, d);

            // ako je danasnji termin prosao, gura se na prvi sljedeci valjan dan
            var pocetak = now.Date;
            if (!DanValja(now.Date, slot, d) || now.TimeOfDay >= slot.To)
                pocetak = now.Date.AddDays(1);

            var day = PrviValjanDan(pocetak, slot, d);

            list.Add(new PlanItem
            {
                C = c,
                Slot = slot,
                Day = day,
                IsFollowUp = fu,
                Why = fu ? Lang.T("today.why", c.DaysWaiting()) : Opis(d)
            });
        }

        return list
            .OrderBy(p => p.Day)
            .ThenBy(p => p.Slot.From)
            .ThenByDescending(p => p.IsFollowUp)
            .ThenBy(p => p.C.DatePrepared)
            .ThenBy(p => p.C.Firma)
            .ToList();
    }

    static string Opis(Djelatnost d) => Lang.DjelatnostLabel(d);

    public static string DanLabel(DateTime day, DateTime now)
    {
        var diff = (day.Date - now.Date).Days;
        if (diff == 0) return Lang.T("day.today");
        if (diff == 1) return Lang.T("day.tomorrow");
        string[] daniKeys = { "day.sun", "day.mon", "day.tue", "day.wed",
                              "day.thu", "day.fri", "day.sat" };
        if (diff < 7) return Lang.T(daniKeys[(int)day.DayOfWeek]);
        return day.ToString("dd.MM.");
    }

    /// Da li je termin trenutno aktivan.
    public static bool Sada(Slot s, DateTime now, DateTime day) =>
        day.Date == now.Date && now.TimeOfDay >= s.From && now.TimeOfDay < s.To;
}
