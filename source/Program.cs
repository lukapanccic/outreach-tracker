namespace OutreachTracker;

static class Program
{
    static string ConfigPath
    {
        get
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "OutreachTracker");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "root.txt");
        }
    }

    public static void SaveRoot(string root)
    {
        try { File.WriteAllText(ConfigPath, root); } catch { }
    }

    static string? DetectRoot()
    {
        // 1. zapamceni folder
        try
        {
            if (File.Exists(ConfigPath))
            {
                var saved = File.ReadAllText(ConfigPath).Trim();
                if (Repository.LooksLikeRoot(saved)) return saved;
            }
        }
        catch { }

        // 2. exe je u <root>\outreach-app\ ili u samom rootu - idi navise
        var dir = AppContext.BaseDirectory;
        for (int i = 0; i < 4 && !string.IsNullOrEmpty(dir); i++)
        {
            if (Repository.LooksLikeRoot(dir)) return dir;
            dir = Path.GetDirectoryName(dir.TrimEnd(Path.DirectorySeparatorChar)) ?? "";
        }

        // 3. Desktop\instagram
        var guess = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "instagram");
        if (Repository.LooksLikeRoot(guess)) return guess;

        return null;
    }

    public static string? AskForRoot(IWin32Window? owner)
    {
        using var fbd = new FolderBrowserDialog
        {
            Description = "Izaberi glavni folder (onaj koji sadrzi 'outreach' i foldere oglasa)",
            UseDescriptionForTitle = true
        };
        if (fbd.ShowDialog(owner) != DialogResult.OK) return null;
        if (!Repository.LooksLikeRoot(fbd.SelectedPath))
        {
            var r = MessageBox.Show(
                "U tom folderu ne vidim ni outreach\\outreach-tracker.md ni foldere oglasa.\n\nSvejedno koristiti?",
                "Provjera", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (r != DialogResult.Yes) return null;
        }
        return fbd.SelectedPath;
    }

    public static bool RestartRequested;

    [STAThread]
    static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        var root = DetectRoot() ?? AskForRoot(null);
        if (root == null) return;

        SaveRoot(root);
        var repo = new Repository(root);
        do
        {
            RestartRequested = false;
            Application.Run(new MainForm(repo));
        } while (RestartRequested);
    }
}
