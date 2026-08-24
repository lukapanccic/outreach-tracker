using System.Text;

namespace OutreachTracker;

/// Brojke za stranicu "Pregled". Cist racun nad listama, bez prozora -
/// moze se provjeriti i van aplikacije.
public class Metrics
{
    public int SentToday { get; init; }
    public int SentWeek { get; init; }
    public int TotalSent { get; init; }
    public int Responded { get; init; }
    /// Procenat odgovora od poslatih. 0 ako nista nije poslato.
    public double Rate => TotalSent > 0 ? 100.0 * Responded / TotalSent : 0;

    /// Poslati, bez odgovora, cekaju podsjetnik. Najduzi cekaci prvi.
    public List<Contact> Due { get; init; } = new();
    /// Pripremljeni pa zaboravljeni. Najstariji prvi.
    public List<Contact> Stale { get; init; } = new();

    public static int DnevniCilj => Settings.Current.DailyGoal;
    public static int SedmicniCilj => Settings.Current.WeeklyGoal;

    public static Metrics Compute(IEnumerable<Contact> contacts, DateTime today)
    {
        var list = contacts as IList<Contact> ?? contacts.ToList();
        var weekAgo = today.AddDays(-6);

        return new Metrics
        {
            SentToday = list.Count(c => c.SentDateParsed?.Date == today),
            SentWeek = list.Count(c => c.SentDateParsed != null && c.SentDateParsed.Value.Date >= weekAgo),
            TotalSent = list.Count(c => c.SentDateParsed != null),
            Responded = list.Count(c => c.Status == "odgovorio" || c.Status == "gotovo"
                                        || !string.IsNullOrWhiteSpace(c.Response)),
            Due = list.Where(c => c.IsFollowUpDue()).OrderByDescending(c => c.DaysWaiting()).ToList(),
            Stale = list.Where(c => c.IsStalePrepared()).OrderBy(c => c.DatePrepared).ToList()
        };
    }

    /// Jedan red o oglasima ispod brojki.
    public static string AdsLine(IReadOnlyList<Ad> ads, int? publishedUpTo, DateTime today)
    {
        int posted = ads.Count(a => a.IsPosted);
        int waiting = ads.Count(a => !a.IsPosted && a.DateParsed != null && a.DateParsed.Value.Date <= today);
        int dmFromAds = ads.Sum(a => AdResults.Num(a.Results.Poruke) ?? 0);
        int withStats = ads.Count(a => a.Results.Any);

        var sb = new StringBuilder();
        sb.Append(Lang.T("dash.ads.total", ads.Count, posted));
        if (publishedUpTo != null) sb.Append(Lang.T("dash.ads.upTo", publishedUpTo.Value));
        if (waiting > 0) sb.Append(Lang.T("dash.ads.waiting", waiting));
        if (withStats > 0) sb.Append(Lang.T("dash.ads.withStats", withStats));
        if (dmFromAds > 0) sb.Append(Lang.T("dash.ads.dms", dmFromAds));
        return sb.ToString();
    }
}
