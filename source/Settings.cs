using System.Text.Json;

namespace OutreachTracker;

/// Podesivi ciljevi i pragovi. Cuva se u %AppData%\OutreachTracker\settings.json,
/// odvojeno od podataka u outreach-app\data - ovo je licno podesavanje po masini,
/// ne dio baze koju dijele promptovi i aplikacija.
public class Settings
{
    public int DailyGoal { get; set; } = 10;
    public int WeeklyGoal { get; set; } = 50;
    public int FollowUpDays { get; set; } = 4;
    public int StaleDays { get; set; } = 2;

    public static Settings Current { get; private set; } = Load();

    static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OutreachTracker", "settings.json");

    static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath));
                if (s != null) return Normalize(s);
            }
        }
        catch { }
        return new Settings();
    }

    static Settings Normalize(Settings s)
    {
        if (s.DailyGoal <= 0) s.DailyGoal = 10;
        if (s.WeeklyGoal <= 0) s.WeeklyGoal = 50;
        if (s.FollowUpDays <= 0) s.FollowUpDays = 4;
        if (s.StaleDays <= 0) s.StaleDays = 2;
        return s;
    }

    public static void Save(Settings s)
    {
        Current = Normalize(s);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(Current));
        }
        catch { }
    }
}
