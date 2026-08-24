using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;

namespace OutreachTracker;

public enum ThemeMode { Light, Dark, System }

public static class Theme
{
    public static ThemeMode Mode { get; private set; } = Load();
    static bool D => Mode == ThemeMode.Dark || (Mode == ThemeMode.System && SystemIsDark());

    /// Windows 10 1809+/11: HKCU\...\Personalize\AppsUseLightTheme, 0 = tamna tema za aplikacije.
    static bool SystemIsDark()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("AppsUseLightTheme") is int v) return v == 0;
        }
        catch { }
        return false;
    }

    public static void Set(ThemeMode mode)
    {
        Mode = mode;
        try
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OutreachTracker");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "theme.txt"), mode.ToString());
        }
        catch { }
    }

    static ThemeMode Load()
    {
        try
        {
            var p = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OutreachTracker", "theme.txt");
            if (File.Exists(p) && Enum.TryParse<ThemeMode>(File.ReadAllText(p).Trim(), out var m)) return m;
        }
        catch { }
        return ThemeMode.Light;
    }

    // Sidebar stays the same dark navy in both modes - it reads fine against either page background.
    public static Color SidebarBg     => Color.FromArgb(23, 26, 33);
    public static Color SidebarHover  => Color.FromArgb(38, 43, 54);
    public static Color SidebarActive => Color.FromArgb(45, 51, 64);
    public static Color SidebarText   => Color.FromArgb(150, 157, 170);
    public static Color SidebarTextOn => Color.White;
    public static Color SidebarDim    => Color.FromArgb(105, 112, 125);

    public static Color PageBg  => D ? Color.FromArgb(17, 18, 21)  : Color.FromArgb(244, 245, 247);
    public static Color Surface => D ? Color.FromArgb(28, 30, 35)  : Color.White;
    public static Color Border  => D ? Color.FromArgb(54, 57, 66)  : Color.FromArgb(226, 228, 233);
    public static Color Text    => D ? Color.FromArgb(230, 231, 235) : Color.FromArgb(24, 27, 35);
    public static Color Muted   => D ? Color.FromArgb(145, 150, 163) : Color.FromArgb(112, 119, 132);
    public static Color TextDim => D ? Color.FromArgb(165, 170, 182) : Color.FromArgb(90, 96, 108);

    public static Color Accent     => D ? Color.FromArgb(108, 99, 255) : Color.FromArgb(79, 70, 229);
    public static Color AccentSoft => D ? Color.FromArgb(40, 38, 66)   : Color.FromArgb(238, 237, 254);
    public static Color AccentDark => D ? Color.FromArgb(88, 80, 220)  : Color.FromArgb(63, 55, 201);

    public static Color Danger      => D ? Color.FromArgb(239, 83, 80)  : Color.FromArgb(185, 28, 28);
    public static Color DangerSoft  => D ? Color.FromArgb(58, 28, 28)   : Color.FromArgb(254, 241, 241);
    public static Color DangerSelected => D ? Color.FromArgb(72, 34, 34) : Color.FromArgb(252, 222, 222);
    public static Color Warn        => D ? Color.FromArgb(224, 155, 63) : Color.FromArgb(170, 100, 8);
    public static Color WarnSoft    => D ? Color.FromArgb(54, 43, 20)   : Color.FromArgb(255, 251, 239);
    public static Color Success     => D ? Color.FromArgb(52, 199, 140) : Color.FromArgb(4, 116, 84);
    public static Color SuccessSoft => D ? Color.FromArgb(20, 46, 38)   : Color.FromArgb(233, 248, 241);
    public static Color NeutralSoft => D ? Color.FromArgb(42, 45, 52)   : Color.FromArgb(238, 240, 243);

    public static Color GridLine   => D ? Color.FromArgb(44, 47, 54) : Color.FromArgb(238, 240, 243);
    public static Color HoverBg    => D ? Color.FromArgb(38, 41, 48) : Color.FromArgb(248, 249, 250);
    public static Color HoverBorder=> D ? Color.FromArgb(70, 74, 84) : Color.FromArgb(200, 203, 210);
    public static Color PreviewBg  => D ? Color.FromArgb(24, 26, 31) : Color.FromArgb(250, 250, 251);

    public const string FN = "Segoe UI";
    public static readonly Font Body    = new(FN, 9.5f);
    public static readonly Font BodyB   = new(FN, 9.5f, FontStyle.Bold);
    public static readonly Font Small   = new(FN, 8.5f);
    public static readonly Font SmallB  = new(FN, 8.25f, FontStyle.Bold);
    public static readonly Font Tiny    = new(FN, 8f);
    public static readonly Font H1      = new(FN, 15f, FontStyle.Bold);
    public static readonly Font H2      = new(FN, 10.5f, FontStyle.Bold);
    public static readonly Font StatNum = new(FN, 25f, FontStyle.Bold);
    public static readonly Font Brand   = new(FN, 12f, FontStyle.Bold);
    public static readonly Font Msg     = new(FN, 9.5f);

    public static GraphicsPath RoundPath(Rectangle r, int radius)
    {
        var p = new GraphicsPath();
        if (radius <= 0 || r.Width <= 0 || r.Height <= 0) { p.AddRectangle(r); return p; }
        int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void FillRound(Graphics g, Rectangle r, int radius, Color fill, Color? border = null)
    {
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = RoundPath(new Rectangle(r.X, r.Y, r.Width - 1, r.Height - 1), radius))
        {
            using var b = new SolidBrush(fill);
            g.FillPath(b, path);
            if (border.HasValue)
            {
                using var p = new Pen(border.Value);
                g.DrawPath(p, path);
            }
        }
        g.SmoothingMode = old;
    }

    /// Mala oznaka u boji (pill) - koristi se za status u tabeli.
    public static void DrawPill(Graphics g, Rectangle bounds, string text, Color fg, Color bg, Font font)
    {
        if (string.IsNullOrEmpty(text)) return;
        var sz = TextRenderer.MeasureText(g, text, font, new Size(int.MaxValue, int.MaxValue),
                                          TextFormatFlags.NoPadding);
        int w = Math.Min(sz.Width + 18, bounds.Width - 4);
        int h = Math.Min(sz.Height + 8, bounds.Height - 8);
        var r = new Rectangle(bounds.X + 6, bounds.Y + (bounds.Height - h) / 2, w, h);
        FillRound(g, r, h / 2, bg);
        TextRenderer.DrawText(g, text, font, r, fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    public static (Color fg, Color bg) StatusColors(string status) => status switch
    {
        "poslato"      => (Accent, AccentSoft),
        "odgovorio"    => (Success, SuccessSoft),
        "gotovo"       => (Success, SuccessSoft),
        "odbio"        => (Muted, NeutralSoft),
        _              => (TextDim, NeutralSoft),
    };

    public static void DoubleBuffer(Control c)
    {
        typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)
                       ?.SetValue(c, true, null);
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
    const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

    /// Zatamni naslovnu traku prozora da prati temu (Windows 10 1809+ / 11).
    public static void ApplyTitleBar(IntPtr hwnd)
    {
        try
        {
            int value = D ? 1 : 0;
            DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref value, sizeof(int));
        }
        catch { }
    }

    public static void StyleGrid(DataGridView g,
        Func<DataGridViewCellPaintingEventArgs, (Color fg, Color bg)?>? pill = null)
    {
        DoubleBuffer(g);
        g.BorderStyle = BorderStyle.None;
        g.BackgroundColor = Surface;
        g.GridColor = GridLine;
        g.AdvancedCellBorderStyle.All = DataGridViewAdvancedCellBorderStyle.None;
        g.AdvancedCellBorderStyle.Bottom = DataGridViewAdvancedCellBorderStyle.Single;
        g.AdvancedColumnHeadersBorderStyle.All = DataGridViewAdvancedCellBorderStyle.None;
        g.AdvancedColumnHeadersBorderStyle.Bottom = DataGridViewAdvancedCellBorderStyle.Single;
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        g.EnableHeadersVisualStyles = false;
        g.ColumnHeadersDefaultCellStyle.BackColor = Surface;
        g.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
        g.ColumnHeadersDefaultCellStyle.Font = SmallB;
        g.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
        g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Surface;
        g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Muted;
        g.ColumnHeadersHeight = 36;
        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        g.RowTemplate.Height = 34;
        g.DefaultCellStyle.Font = Body;
        g.DefaultCellStyle.ForeColor = Text;
        g.DefaultCellStyle.BackColor = Surface;
        g.DefaultCellStyle.SelectionBackColor = AccentSoft;
        g.DefaultCellStyle.SelectionForeColor = Text;
        g.DefaultCellStyle.Padding = new Padding(8, 0, 4, 0);
        g.RowHeadersVisible = false;
        g.AllowUserToResizeRows = false;
        g.AllowUserToResizeColumns = false;
        g.AllowUserToOrderColumns = false;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        g.MultiSelect = false;
        g.ReadOnly = true;
        g.AllowUserToAddRows = false;
        g.AllowUserToDeleteRows = false;
        g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        g.ScrollBars = ScrollBars.Vertical;

        // Jedan handler za sve: bez focus okvira, bez vertikalnih linija,
        // sam crtam tanku donju liniju i (po potrebi) oznaku u boji.
        g.CellPainting += (s, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Graphics == null) return;

            var parts = e.PaintParts
                        & ~DataGridViewPaintParts.Focus
                        & ~DataGridViewPaintParts.Border;

            var pc = pill?.Invoke(e);
            if (pc != null) parts &= ~DataGridViewPaintParts.ContentForeground;

            e.Paint(e.CellBounds, parts);

            if (pc != null)
                DrawPill(e.Graphics, e.CellBounds, e.FormattedValue?.ToString() ?? "",
                         pc.Value.fg, pc.Value.bg, SmallB);

            using (var pen = new Pen(GridLine))
                e.Graphics.DrawLine(pen, e.CellBounds.Left, e.CellBounds.Bottom - 1,
                                         e.CellBounds.Right, e.CellBounds.Bottom - 1);

            e.Handled = true;
        };
    }
}
